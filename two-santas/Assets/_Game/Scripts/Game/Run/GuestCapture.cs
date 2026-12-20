using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Keep one frame encoding while the GPU fills the other. If both slots
        // are occupied, skip the camera render instead of queuing stale frames.
        sealed class GuestSlot
        {
            public byte[] rgba;
            public volatile bool busy;
            public bool reading;
            public AsyncGPUReadbackRequest request;
        }

        readonly GuestSlot[] guestSlots={new GuestSlot(),new GuestSlot()};
        readonly object guestPublishLock=new object();
        RenderTexture guestSurface;
        Texture2D guestSyncBuffer;
        GraphicsFormat guestFormat;
        GuestSlot preparedSlot;
        int guestJpegQuality;
        long captureSerial,publishedSerial;
        bool captureLogged;
        volatile bool captureDisposed;
        volatile string captureFallback;

        bool PrepareGuestCapture(int quality)
        {
            preparedSlot=null;
            if(captureDisposed)return false;
            bool firstBusy=guestSlots[0].busy,secondBusy=guestSlots[1].busy;
            if(firstBusy&&secondBusy)return false;
            int width=quality<=0?640:quality==1?800:960;
            int height=width*9/16;
            if(!guestSurface||guestSurface.width!=width||!guestSurface.IsCreated())
            {
                // The texture and its byte arrays must outlive their requests.
                if(firstBusy||secondBusy)return false;
                ReleaseGuestSurface();
                guestSurface=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32)
                {
                    name="Guest camera",antiAliasing=1,useMipMap=false
                };
                if(!guestSurface.Create())
                {
                    ReleaseGuestSurface();
                    return false;
                }
                cams[1].allowMSAA=false;
                cams[1].targetTexture=guestSurface;
                // Request an explicit channel order on both Metal and Direct3D.
                // Preserve the render target's transfer function and camera orientation.
                guestFormat=guestSurface.sRGB?GraphicsFormat.R8G8B8A8_SRGB:GraphicsFormat.R8G8B8A8_UNorm;
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-santaSyncCapture")>=0||
                    !SystemInfo.supportsAsyncGPUReadback||
                    !SystemInfo.IsFormatSupported(guestSurface.graphicsFormat,GraphicsFormatUsage.ReadPixels)||
                    !SystemInfo.IsFormatSupported(guestFormat,GraphicsFormatUsage.ReadPixels))
                    captureFallback="synchronous readback";
                if(captureFallback==null)
                    foreach(var slot in guestSlots)slot.rgba=new byte[width*height*4];
                if(!captureLogged)
                {
                    Debug.Log($"Guest capture {width}x{height} async={captureFallback==null}");
                    captureLogged=true;
                }
            }
            guestJpegQuality=quality<=0?50:quality==1?61:70;
            preparedSlot=guestSlots[firstBusy?1:0];
            return true;
        }

        void CaptureGuestFrame(GuestLink session,string hud)
        {
            var slot=preparedSlot;
            preparedSlot=null;
            if(slot==null||slot.busy||captureDisposed||session!=link||!guestSurface)return;
            int width=guestSurface.width,height=guestSurface.height,quality=guestJpegQuality;
            var format=guestFormat;
            long frame=++captureSerial;
            if(captureFallback!=null)
            {
                if(!guestSyncBuffer)
                {
                    guestSyncBuffer=new Texture2D(width,height,TextureFormat.RGB24,false,!guestSurface.sRGB);
                    if(captureFallback!="synchronous readback")
                        Debug.LogWarning($"Guest capture switched to ReadPixels: {captureFallback}");
                }
                var previous=RenderTexture.active;
                try
                {
                    RenderTexture.active=guestSurface;
                    guestSyncBuffer.ReadPixels(new Rect(0,0,width,height),0,0,false);
                }
                finally {RenderTexture.active=previous;}
                PublishGuestFrame(session,frame,guestSyncBuffer.EncodeToJPG(quality),hud);
                return;
            }

            slot.busy=slot.reading=true;
            try
            {
                slot.request=AsyncGPUReadback.Request(guestSurface,0,format,request=>
                {
                    slot.reading=false;
                    bool queued=false;
                    try
                    {
                        if(captureDisposed||session!=link)return;
                        if(request.hasError){captureFallback="GPU readback failed";return;}
                        // Unity owns this view only until the request expires. Copy
                        // into the slot now, before handing anything to the worker.
                        var data=request.GetData<byte>();
                        if(data.Length!=slot.rgba.Length){captureFallback="unexpected pixel layout";return;}
                        data.CopyTo(slot.rgba);
                        queued=ThreadPool.QueueUserWorkItem(_=>
                        {
                            try
                            {
                                if(captureDisposed)return;
                                var jpeg=ImageConversion.EncodeArrayToJPG(slot.rgba,format,(uint)width,(uint)height,0,quality);
                                if(jpeg==null||jpeg.Length==0){captureFallback="empty JPEG";return;}
                                PublishGuestFrame(session,frame,jpeg,hud);
                            }
                            catch(Exception e){captureFallback=e.Message;}
                            finally {slot.busy=false;}
                        });
                    }
                    catch(Exception e){captureFallback=e.Message;}
                    finally {if(!queued)slot.busy=false;}
                });
            }
            catch(Exception e)
            {
                captureFallback=e.Message;
                slot.reading=slot.busy=false;
            }
        }

        void PublishGuestFrame(GuestLink session,long frame,byte[] jpeg,string hud)
        {
            // Compression can finish out of order. Publish the HUD sampled on
            // the rendering frame only alongside that exact image.
            lock(guestPublishLock)
            {
                if(captureDisposed||frame<=publishedSerial)return;
                session.Publish(jpeg,hud);
                publishedSerial=frame;
            }
        }

        void ReleaseGuestSurface()
        {
            if(guestSurface)
            {
                if(cams[1]&&cams[1].targetTexture==guestSurface)cams[1].targetTexture=null;
                guestSurface.Release();
                Destroy(guestSurface);
                guestSurface=null;
            }
            if(guestSyncBuffer){Destroy(guestSyncBuffer);guestSyncBuffer=null;}
        }

        void DisposeGuestCapture()
        {
            lock(guestPublishLock)captureDisposed=true;
            preparedSlot=null;
            // Outstanding encoders own managed bytes only. Wait just for our
            // texture readers, never for unrelated GPU work or the worker pool.
            foreach(var slot in guestSlots)
                if(slot.reading&&!slot.request.done)slot.request.WaitForCompletion();
            ReleaseGuestSurface();
        }
    }
}
