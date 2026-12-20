using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        AudioClip bellySpring;
        float reboundReady;

        bool IsBelly(int i) => actors[i] && actors[i].BellyDown;

        void ResetBelly()
        {
            reboundReady = 0;
            foreach (var santa in actors)
                if (santa) santa.CancelPose();
        }

        void ToggleBelly(int i)
        {
            if (IsBelly(i))
            {
                actors[i].CancelPose();
                CityNotice(i, "다시 일어났어요", .8f);
                return;
            }
            if (IsBelly(1-i))
            {
                CityNotice(i, "친구 배 위에서 점프하세요");
                return;
            }
            if (!actors[i].PrepareBelly())
            {
                CityNotice(i, "평평한 바닥에서 G를 눌러요");
                return;
            }
            CityNotice(i, "배 준비 완료   ·   G로 일어나기");
            CityNotice(1-i, "친구 배 위에서 점프하세요", 2.4f);
            music.PlayOneShot(thump, .4f);
        }

        void StepBelly()
        {
            if (Time.fixedTime < reboundReady) return;
            int i = IsBelly(0) ? 0 : IsBelly(1) ? 1 : -1;
            if (i < 0) return;
            int j = 1 - i;
            Santa support = actors[i], jumper = actors[j];
            if (jumper.State != SantaState.Normal) return;

            // Partners pass through each other. Only catch feet crossing the
            // belly on descent, with enough depth to catch a fast return.
            float impact = -jumper.Body.linearVelocity.y;
            Vector3 delta = jumper.Feet - support.Feet;
            float height = delta.y;
            float top = support.BellyHeight;
            float depth = Mathf.Max(.55f, impact * Time.fixedDeltaTime + .1f);
            if (impact < .65f || height > top || height < Mathf.Max(.32f, top - depth)) return;
            delta.y = 0;
            float radius = .59f + .85f * support.Capsule.radius;
            if (delta.sqrMagnitude > radius * radius ||
                Physics.Linecast(support.Center, jumper.Feet + Vector3.up * .1f, 1, QueryTriggerInteraction.Ignore))
                return;

            // Aim at an apex relative to the street, even when a contact is
            // sampled slightly late. Repeated jumps cannot build infinite height.
            float apex = Mathf.Clamp(4.78f + (Kg(i) - Kg(j)) * .016f + (impact - 4.5f) * .082f, 3f, 6.4f);
            float gravity = PhysicsTuning.Current.gravity;
            float upwards = Mathf.Sqrt(2 * gravity * (apex - height)) + .5f * gravity * Time.fixedDeltaTime;
            float edge = Mathf.InverseLerp(.18f, radius, delta.magnitude);
            jumper.Rebound(upwards, delta.normalized * (4.2f * edge));
            reboundReady = Time.fixedTime + .28f;
            support.GetComponent<SantaVisual>().Spring();
            if (!bellySpring) bellySpring = MakeSpringSound();
            music.PlayOneShot(bellySpring, .84f);
            CityNotice(j, "방향을 잡아 착지하세요", .9f);
            CityBounced(i, j);
        }

        static AudioClip MakeSpringSound()
        {
            const int rate = 44100;
            var samples = new float[rate / 2];
            float phase = 0;
            for (int n = 0; n < samples.Length; n++)
            {
                float t = n / (float)rate;
                float hz = 510 - 350 * Mathf.Exp(-12 * t) + 135 * Mathf.Sin(65 * t) * Mathf.Exp(-7 * t);
                phase += 2 * Mathf.PI * hz / rate;
                float envelope = Mathf.Min(t * 180, 1) * Mathf.Exp(-11 * t);
                samples[n] = (.5f * Mathf.Sin(phase) + .12f * Mathf.Sin(2 * phase)) * envelope;
            }
            var clip = AudioClip.Create("Belly spring", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
