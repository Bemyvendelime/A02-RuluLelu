using TwoSantas.Game;

namespace TwoSantas.Tests.Play
{
    public sealed class FakeInput : ISantaInput
    {
        public InputFrame Next;

        public InputFrame Read()
        {
            InputFrame value = Next;
            Next.Jump = Next.Grab = Next.Punch = false;
            return value;
        }
    }
}
