using UnityEngine;

namespace TwoSantas.Game
{
    public struct InputFrame
    {
        public Vector2 Move;
        public bool Jump, Punch, Grab, Share;
        public int Gesture; // 1 cheer, 2 point, 3 no, 4 thumbs-up
    }
}
