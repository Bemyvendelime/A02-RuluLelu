using UnityEngine;

namespace TwoSantas.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        private Camera lens;
        private Vector3 rest;
        private Rect area;
        private float aspect, shake;

        public void Frame(Rect area)
        {
            this.area = area;
            lens = GetComponent<Camera>();
            lens.fieldOfView = 35;
            aspect = lens.aspect;
            transform.rotation = Quaternion.Euler(12, 0, 0);

            // 앞뒤 벽의 여덟 모서리를 카메라 좌표로 옮겨 필요한 최소 거리를 구한다.
            float slope = Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * .5f);
            float distance = 0;
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var offset = new Vector3(area.width * .5f, y * area.height * .5f, z * HouseData.Depth * .5f);
                var corner = transform.InverseTransformDirection(offset);
                float extent = Mathf.Max(corner.x / aspect, Mathf.Abs(corner.y));
                distance = Mathf.Max(distance, extent / slope - corner.z);
            }
            rest = (Vector3)area.center - transform.forward * (distance + .4f);
            transform.position = rest;
        }

        internal void Impact(bool transferred) => shake = .14f;

        private void LateUpdate()
        {
            if (!lens) return;
            if (aspect != lens.aspect) Frame(area);
            shake = Mathf.Max(0, shake - Time.deltaTime);
            float phase = shake * 105;
            var wobble = new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 1.4f) * .6f, 0);
            transform.position = rest + wobble * (.75f * shake * PhysicsTuning.Current.impact);
        }
    }
}
