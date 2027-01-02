using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The player's hands while they fight with the game's own weapons (2026-12-29): the fingers stay round the handle through every
    /// blow, and string, arrow and hand go together when a bow is drawn or a crossbow loaded. Each frame is a sixtieth of a second.
    /// </summary>
    public sealed class HandsOnWeaponsTests : EffectStage
    {
        private static readonly string[] Blades =
        {
            "Fighter longsword", "Fighter greatsword", "Fighter mace", "Fighter axe_shield", "Ranger hunting_knives", "Ranger spear", "Rogue daggers", "Rogue short_sword", "Wizard staff", "Wizard ritual_dagger",
        };
        // How far from a handle's surface the bones of a finger may be that lies on it, metres.
        private const float OnTheHandle = 0.03f;
        // From the middle of its fingers to a string that a hand draws, metres.
        private const float NearAString = 0.07f;
        // The most that a hand turns in a sixtieth of a second while it loads, degrees: more, and it has flipped over.
        private const float TurnsAtMost = 30f;

        private readonly List<ClassConfig> _armed = new List<ClassConfig>();
        private ClassConfig _class;
        private Transform _view;
        private ArmRig _right, _left;
        private RangedAttack _ranged;
        private Watcher _watch;

        /// <summary>Looks once a frame, when weapon and arms have been put in their places, and keeps the first thing that is wrong.</summary>
        [DefaultExecutionOrder(10000)]
        private sealed class Watcher : MonoBehaviour
        {
            public System.Func<string> Look;
            public string Wrong;

            private void LateUpdate()
            {
                if (Wrong == null && Look != null) Wrong = Look();
            }
        }

        [TearDown]
        public void PutDown()
        {
            Time.captureDeltaTime = 0f;
            foreach (ClassConfig c in _armed) if (!UnityEditor.AssetDatabase.Contains(c)) Object.Destroy(c);   // with its own first weapon it is the class itself
            _armed.Clear();
        }

        [UnityTest]
        public IEnumerator TheFingers_StayRoundTheHandle_ThroughEveryBlow([ValueSource(nameof(Blades))] string weapon)
        {
            yield return Take(weapon);
            LongswordAttack melee = Arena.Player.Sword;
            float forearm = Vector3.Distance(_right.Fore.position, _right.Hand.position);
            string when = "at rest";
            HandHold hands = _class.Held.Hands;
            _watch.Look = () =>
            {
                string wrong = Off(_right, _view, hands.Right, "right");
                if (wrong == null && hands.Left.Holds) wrong = Off(_left, _view, hands.Left, "left");
                else if (wrong == null && _class.Visual.Twin) wrong = Off(_left, _view.parent.Find("LeftViewModel"), hands.Right, "left");
                float now = Vector3.Distance(_right.Fore.position, _right.Hand.position);
                if (wrong == null && Mathf.Abs(now - forearm) > 0.001f) wrong = $"the forearm is {now:0.000} m long, and was {forearm:0.000} m";
                return wrong == null ? null : $"{wrong} {when}";
            };
            for (int step = 0; step < melee.Weapon.Steps.Length; step++)
            {
                SwingStep s = melee.Weapon.Steps[step];
                Keys.PressAttack();
                for (float t = 0f; t < s.Windup + s.Active + s.Recovery; t += Time.deltaTime)
                {
                    when = $"in blow {step + 1} ({s.Path}), {t:0.00} s after it was called for";
                    yield return null;
                    if (t > 0.05f && t < s.Windup) Assert.IsFalse(melee.IsIdle, "it strikes");
                    Assert.IsNull(_watch.Wrong, _watch.Wrong);
                }
            }
        }

        [UnityTest]
        public IEnumerator ABow_IsDrawnByItsString_WithTheArrowOnIt()
        {
            yield return Take("Ranger longbow");
            HandHold hands = _class.Held.Hands;
            Transform arrow = _view.Find("Shot");
            Assert.IsTrue(arrow != null && arrow.gameObject.activeSelf, "an arrow is on the string");

            _watch.Look = () => !arrow.gameObject.activeSelf ? null : OffString(hands, arrow, String()) ?? Off(_left, _view, hands.Left, "left");
            Keys.AttackHeld = true;
            yield return Wait(_ranged.Config.DrawTime + 0.2f);
            Assert.IsNull(_watch.Wrong, _watch.Wrong);
            Assert.Greater(String(), 0.99f, "of the way the string is drawn");

            _watch.Look = null;
            Keys.AttackHeld = false;
            yield return null;
            yield return null;
            Assert.Less(String(), 0.2f, "of the way the string is drawn once it is let go");
            Assert.IsFalse(arrow.gameObject.activeSelf, "the arrow has gone");
            yield return Wait(1.2f);
            Assert.IsTrue(arrow.gameObject.activeSelf, "the next arrow");
            _watch.Look = () => OffString(hands, arrow, 0f);
            yield return Wait(0.1f);
            Assert.IsNull(_watch.Wrong, _watch.Wrong);
        }

        [UnityTest]
        public IEnumerator ACrossbow_IsLoadedByHand([Values("Ranger crossbow", "Rogue hand_crossbow")] string weapon)
        {
            yield return Take(weapon);
            HandHold hands = _class.Held.Hands;
            Transform bolt = _view.Find("Shot");
            ArmRig loads = hands.Left.Holds ? _right : _left;
            Assert.IsTrue(bolt.gameObject.activeSelf, "a bolt is in its groove");
            Assert.AreEqual(1f, String(), 0.01f, "it is carried with its string drawn");
            // Until 2026-12-31 the fingers lay across the top of the stock.
            float Above(int joint) => _view.InverseTransformPoint(_right.Joints[joint].position).y - hands.Right.At.y;
            for (int f = 1; f < ArmRig.Fingers; f++)
                Assert.Less((Above(f * ArmRig.FingerJoints) + Above(f * ArmRig.FingerJoints + 1)) * 0.5f, -hands.Right.Thick * 0.5f, $"finger {f} goes round beneath the stock, where the trigger is");
            Assert.Greater(Above(ArmRig.FingerJoints - 1), hands.Right.Thick * 0.5f, "the thumb lies over it");

            Keys.AttackHeld = true;
            yield return null;
            yield return null;
            Keys.AttackHeld = false;
            Assert.IsTrue(_ranged.IsReloading, "it has been shot");
            Assert.IsFalse(bolt.gameObject.activeSelf, "the bolt has gone");
            bool drew = false, brought = false;
            float before = String();
            Quaternion turned = Quaternion.Inverse(_view.rotation) * loads.Hand.rotation;
            float most = 0f, when = 0f;
            _watch.Look = () =>
            {
                Quaternion turns = Quaternion.Inverse(_view.rotation) * loads.Hand.rotation;
                float turn = Quaternion.Angle(turned, turns);
                turned = turns;
                if (turn > most && _ranged.IsReloading && _ranged.Reload > 0.03f) (most, when) = (turn, _ranged.Reload);   // the hand that comes up from the belt is not looked at yet
                float now = String();
                bool drawn = now > before + 0.002f && now > 0.1f && now < 0.95f;
                before = now;
                if (drawn)
                {
                    drew = true;
                    float off = Vector3.Distance(Fingers(loads), _view.TransformPoint(hands.String + hands.Pull * now));
                    if (off > NearAString) return $"the hand is {off:0.000} m from the string that it draws, {now:0.00} of the way";
                }
                if (!bolt.gameObject.activeSelf || brought) return null;
                brought = true;
                float away = Vector3.Distance(Fingers(loads), bolt.position);
                return away > 0.1f ? $"the hand is {away:0.000} m from the bolt that it brings" : null;
            };
            while (_ranged.IsReloading) yield return null;
            Assert.IsNull(_watch.Wrong, _watch.Wrong);
            Assert.IsTrue(drew, "the string was drawn");
            Assert.IsTrue(brought, "a bolt was brought");
            Assert.Less(most, TurnsAtMost, $"degrees that the hand turns by at once, {when:0.00} of the way through the reload");
            yield return Wait(0.2f);
            Vector3 nock = bolt.position - bolt.forward * (Length(bolt) * 0.5f);
            Assert.Less(Vector3.Distance(nock, _view.TransformPoint(hands.String + hands.Pull)), 0.012f, "metres from the end of the bolt to the string behind it");
        }

        [UnityTest]
        public IEnumerator AThrownKnife_LeavesTheHand_AndTheHandComesBackWithAnother()
        {
            yield return Take("Rogue throwing_knives");
            Transform held = _view.Find("HeldModel");
            Assert.IsTrue(held.gameObject.activeSelf, "a knife is in the hand");

            Keys.AttackHeld = true;
            yield return null;
            yield return null;
            Keys.AttackHeld = false;
            yield return Wait(0.12f);
            Assert.IsFalse(held.gameObject.activeSelf, "it is thrown: the hand is empty");
            yield return Wait(0.7f);
            Assert.IsTrue(held.gameObject.activeSelf, "the next one");
            _watch.Look = () => Off(_right, _view, _class.Held.Hands.Right, "right");
            yield return Wait(0.1f);
            Assert.IsNull(_watch.Wrong, _watch.Wrong);
        }

        [UnityTest]
        public IEnumerator ASpell_IsCastWithTheStaff_ThatComesBackAfterIt()
        {
            yield return Take("Wizard staff", SkillId.Fireball);
            Vector3 rest = _view.localPosition;
            float ahead = 0f;
            _watch.Look = () =>
            {
                ahead = Mathf.Max(ahead, _view.localPosition.z - rest.z);
                return Off(_right, _view, _class.Held.Hands.Right, "right") ?? Off(_left, _view, _class.Held.Hands.Left, "left");
            };

            Assert.IsTrue(Caster.Cast(0), "it is cast");
            yield return Wait(0.8f);

            Assert.IsNull(_watch.Wrong, _watch.Wrong);
            Assert.Greater(ahead, 0.1f, "metres that the staff is pushed ahead");
            Assert.Less(Vector3.Distance(_view.localPosition, rest), 0.01f, "metres from where it was before");
        }

        [UnityTest]
        public IEnumerator AWhirlwind_SwingsTheWeaponAllTheWayAcross()
        {
            yield return Take("Fighter longsword", SkillId.WhirlwindCleave);
            float blade = Arena.Player.Sword.BladeLength, right = 0f, left = 0f;
            Vector3 rest = _view.localPosition;
            _watch.Look = () =>
            {
                float tip = _view.parent.InverseTransformPoint(_view.TransformPoint(0f, blade, 0f)).x;
                (right, left) = (Mathf.Max(right, tip), Mathf.Min(left, tip));
                return Off(_right, _view, _class.Held.Hands.Right, "right") ?? Off(_left, _view, _class.Held.Hands.Left, "left");
            };

            Assert.IsTrue(Caster.Cast(0), "it is used");
            yield return Wait(0.9f);

            Assert.IsNull(_watch.Wrong, _watch.Wrong);
            Assert.Greater(right, 0.8f, "metres that its tip goes to the right");
            Assert.Less(left, -0.8f, "and to the left");
            Assert.Less(Vector3.Distance(_view.localPosition, rest), 0.01f, "metres from where it was before");
        }

        [UnityTest]
        public IEnumerator OtherGloves_TakeHoldWhereTheBareHandsDid([Values("leather_gloves", "mail_gauntlets", "steel_gauntlets")] string gloves)
        {
            yield return Take("Fighter longsword");
            GameObject arms = UnityEditor.AssetDatabase.LoadAssetAtPath<ArmourConfig>(Config + "ArmourConfig.asset").Pieces.Single(p => p.Piece.ItemId == gloves).Arms;
            SkinnedMeshRenderer before = _right.GetComponentInChildren<SkinnedMeshRenderer>();
            int points = before.sharedMesh.vertexCount;

            Caster.Wear(arms);
            yield return Wait(0.5f);

            ArmRig[] now = Arena.Player.GetComponentsInChildren<ArmRig>(true);
            Assert.AreEqual(2, now.Length, "arms");
            (_right, _left) = (now.Single(a => !a.Left), now.Single(a => a.Left));
            Assert.AreNotEqual(points, _right.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount, "these are others");
            _watch.Look = () => Off(_right, _view, _class.Held.Hands.Right, "right") ?? Off(_left, _view, _class.Held.Hands.Left, "left");
            Keys.PressAttack();
            yield return Wait(1f);
            Assert.IsNull(_watch.Wrong, _watch.Wrong);
        }

        private IEnumerator Take(string weapon, params SkillId[] skills)
        {
            string[] it = weapon.Split(' ');
            var cls = UnityEditor.AssetDatabase.LoadAssetAtPath<ClassConfig>($"{Config}{it[0]}Class.asset");
            Build(cls.Class, new SkillId[0]);
            _class = cls.WithWeapon(it[1]);
            _armed.Add(_class);
            Caster.ApplyClass(_class, skills, new PerkId[0]);
            _ranged = Arena.Player.GetComponent<RangedAttack>();
            _view = GameObject.Find("SwordViewModel").transform;
            ArmRig[] arms = Arena.Player.GetComponentsInChildren<ArmRig>(true);
            _right = arms.Single(a => !a.Left);
            _left = arms.Single(a => a.Left);
            _watch = Arena.Root.AddComponent<Watcher>();
            Time.captureDeltaTime = 1f / 60f;
            yield return Wait(1f);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        // How far the string is drawn, 0 to 1.
        private float String()
        {
            foreach (SkinnedMeshRenderer skin in _view.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int shape = skin.sharedMesh.GetBlendShapeIndex(WeaponView.DrawnShape);
                if (shape >= 0) return skin.GetBlendShapeWeight(shape) / 100f;
            }
            Assert.Fail("it has a string");
            return 0f;
        }

        private static float Length(Transform shot)
        {
            float from = float.MaxValue, to = float.MinValue;
            foreach (Vector3 p in Points(shot.gameObject, shot)) (from, to) = (Mathf.Min(from, p.z), Mathf.Max(to, p.z));
            return to - from;
        }

        // What is wrong with how an arrow lies on its string and its bow, and the hand with it; null = nothing.
        private string OffString(HandHold hands, Transform arrow, float drawn)
        {
            float nock = Vector3.Distance(arrow.position - arrow.forward * (Length(arrow) * 0.5f), _view.TransformPoint(hands.String + hands.Pull * drawn));
            if (nock > 0.012f) return $"the end of the arrow is {nock:0.000} m from the string, {drawn:0.00} of the way";
            float aside = Vector3.Cross(_view.TransformPoint(hands.String + hands.Lies) - arrow.position, arrow.forward).magnitude;
            if (aside > 0.01f) return $"the arrow passes {aside:0.000} m from where it lies on the bow, {drawn:0.00} of the way";
            HandAt hand = hands.Right;
            hand.At += hands.Pull * drawn;
            string wrong = Off(_right, _view, hand, "right");
            return wrong == null ? null : $"{wrong}, {drawn:0.00} of the way";
        }

        // The middle of a hand's four fingers.
        private static Vector3 Fingers(ArmRig arm)
        {
            Vector3 sum = Vector3.zero;
            for (int f = 1; f < ArmRig.Fingers; f++) sum += arm.Joints[f * ArmRig.FingerJoints + 1].position;
            return sum / (ArmRig.Fingers - 1);
        }

        // What is wrong with how a hand holds something; null = its fingers are bent round it: their bones lie outside it, and no further off than a finger is thick.
        private static string Off(ArmRig arm, Transform weapon, HandAt hand, string which)
        {
            if (!arm.isActiveAndEnabled) return $"there is no {which} arm";
            Vector3 at = weapon.TransformPoint(hand.At), along = weapon.TransformDirection(hand.Along == Vector3.zero ? Vector3.up : hand.Along).normalized;
            for (int f = 1; f < ArmRig.Fingers; f++)
                for (int j = 1; j < ArmRig.FingerJoints; j++)
                {
                    float off = Vector3.Cross(arm.Joints[f * ArmRig.FingerJoints + j].position - at, along).magnitude - hand.Thick;
                    if (off <= 0f || off > OnTheHandle) return $"joint {j} of finger {f} of the {which} hand is {off * 1000f:0} mm from the surface of what it holds";
                }
            float away = Vector3.Distance(Fingers(arm), at);
            return away > 0.05f ? $"the fingers of the {which} hand are {away:0.000} m from where it holds" : null;
        }
    }
}
