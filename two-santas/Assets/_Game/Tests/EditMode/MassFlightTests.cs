using NUnit.Framework;
using TwoSantas.Game;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace TwoSantas.Tests.Edit
{
    public sealed class MassFlightTests
    {
        const float Dt = .02f;
        static readonly V Origin = new V(320, 256, 384);
        BoxCollider floor;

        [SetUp]
        public void SetUp()
        {
            floor = new GameObject("Test floor").AddComponent<BoxCollider>();
            floor.transform.position = Origin;
            floor.center = V.down * .25f;
            floor.size = new V(40, .5f, 8);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(floor.gameObject);

        static void Land(MassFlight flight)
        {
            Physics.SyncTransforms();
            for (int i = 0; i < 100; i++)
                if (flight.Step(Dt)) return;
            Assert.Fail("The parcel never touched the floor.");
        }

        [TestCase(9f, 3f, .30f, .50f)]
        [TestCase(14f, -4f, .50f, 1f)]
        public void GroundRoll_IsMeasuredFromFirstContact(float horizontal, float vertical,
            float seconds, float meters)
        {
            var flight = new MassFlight(Origin + V.up, new V(horizontal, vertical, 0));
            Land(flight);
            V firstContact = flight.Position;
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
                Assert.IsFalse(flight.Step(Dt), "A settled parcel must not bounce.");
            Assert.IsTrue(flight.Grounded);
            Assert.AreEqual(V.zero, flight.Velocity);
            Assert.LessOrEqual(V.Distance(firstContact, flight.Position), meters);
        }

        [Test]
        public void Slope_StopsForThreeSecondsThenFallsWhenSupportIsRemoved()
        {
            floor.transform.rotation = Quaternion.Euler(0, 0, 10);
            var flight = new MassFlight(Origin + V.up, V.left * 7);
            Land(flight);
            for (int i = 0; i < 20; i++) flight.Step(Dt);
            V rest = flight.Position;
            for (int i = 0; i < 150; i++) flight.Step(Dt);
            Assert.Less(V.Distance(rest, flight.Position), .05f);
            Assert.IsTrue(flight.Grounded);
            floor.enabled = false;
            Physics.SyncTransforms();
            for (int i = 0; i < 20; i++) flight.Step(Dt);
            Assert.IsFalse(flight.Grounded);
            Assert.Less(flight.Position.y, rest.y - .2f);
        }

        [Test]
        public void RollingPastEdge_DoesNotPinParcelInMidair()
        {
            floor.size = new V(2, .5f, 8);
            var flight = new MassFlight(Origin + new V(.8f, .25f, 0), new V(10, -4, 0));
            Land(flight);
            for (int i = 0; i < 40; i++) flight.Step(Dt);
            Assert.IsFalse(flight.Grounded);
            Assert.Less(flight.Position.y, Origin.y - .2f);
        }

        [Test]
        public void Wall_DoesNotApplyGroundBrakeOrLandingCue()
        {
            floor.transform.rotation = Quaternion.Euler(0, 0, -90);
            Physics.SyncTransforms();
            var flight = new MassFlight(Origin + new V(.3f, 0, 0), new V(-8, 0, 6));
            Assert.IsFalse(flight.Step(Dt));
            Assert.IsFalse(flight.Grounded);
            Assert.Greater(flight.Velocity.x, 0);
            Assert.That(flight.Velocity.z, Is.EqualTo(6f).Within(.01f));
        }

        CapsuleCollider Receiver(V center)
        {
            var receiver = new GameObject("Receiver").AddComponent<CapsuleCollider>();
            receiver.transform.SetParent(floor.transform);
            receiver.gameObject.layer = 2;
            receiver.height = 1.6f;
            receiver.radius = .45f;
            receiver.transform.position = center;
            Physics.SyncTransforms();
            return receiver;
        }

        [TestCase(3.95f, true, true)]
        [TestCase(3.95f, false, false)]
        [TestCase(-8f, false, true)]
        public void Launch_OnlyTheScalesAssistAnUnfacedPartner(float x, bool tutorial, bool expected)
        {
            V start = Origin + V.up * .8f;
            var receiver = Receiver(start + V.right * x);
            var flight = MassFlight.Launch(start, V.left, receiver.transform.position, tutorial);
            Assert.IsFalse(flight.TryCatch(receiver));
            bool caught = false;
            for (int i = 0; i < 55 && !flight.Grounded && !caught; i++)
            {
                flight.Step(Dt);
                caught = flight.TryCatch(receiver);
            }
            Assert.AreEqual(expected, caught);
            if (caught) Assert.IsFalse(flight.Grounded);
        }

        [TestCase(0)] // air
        [TestCase(1)] // rolling
        [TestCase(2)] // at rest
        public void Catch_IsImmediateAndOnlyOnce(int phase)
        {
            var receiver = Receiver(Origin + V.up * .8f + V.forward * 3);
            var flight = new MassFlight(Origin + V.up, V.right * 8);
            Assert.IsFalse(flight.TryCatch(receiver));
            if (phase >= 1) Land(flight);
            if (phase == 2)
                for (int i = 0; i < 20; i++) flight.Step(Dt);
            Assert.AreEqual(phase >= 1, flight.Grounded);
            Assert.AreEqual(phase == 2, flight.Velocity == V.zero);
            receiver.transform.position = new V(flight.Position.x, Origin.y + .8f, flight.Position.z + .4f);
            Physics.SyncTransforms();
            Assert.IsTrue(flight.TryCatch(receiver));
            Assert.IsFalse(flight.TryCatch(receiver));
        }
    }
}
