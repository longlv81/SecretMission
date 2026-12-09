using System;
using NUnit.Framework;
using SecretMission.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace SecretMission.Tests.EditMode
{
    public sealed class InputReaderTests : InputTestFixture
    {
        private const string ActionsPath = "Assets/_Project/Input/InputSystem_Actions.inputactions";

        private InputActionAsset _actions;
        private InputReaderSO _reader;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();

            // Bản sao để test không bật/tắt map của asset project-wide.
            _actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath));
            _reader = CreateReader(_actions);
            _reader.EnableGameplayInput();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(_reader);
            Object.DestroyImmediate(_actions);
            base.TearDown();
        }

        [TestCase(InputReaderSO.MoveActionName)]
        [TestCase(InputReaderSO.JumpActionName)]
        [TestCase(InputReaderSO.DashActionName)]
        [TestCase(InputReaderSO.AttackActionName)]
        [TestCase(InputReaderSO.InteractActionName)]
        [TestCase(InputReaderSO.NinjutsuActionName)]
        [TestCase(InputReaderSO.PauseActionName)]
        public void ActionsAsset_HasPlayerAction(string actionName)
        {
            Assert.IsNotNull(_actions.FindActionMap(InputReaderSO.PlayerMapName).FindAction(actionName));
        }

        [Test]
        public void ActionsAsset_HasUICancel()
        {
            Assert.IsNotNull(_actions.FindActionMap(InputReaderSO.UIMapName).FindAction(InputReaderSO.CancelActionName));
        }

        [Test]
        public void Move_ReadsKeyboardDirection_AndResetsOnRelease()
        {
            Vector2 lastEvent = Vector2.zero;
            _reader.MoveChanged += value => lastEvent = value;

            Press(_keyboard.dKey);
            Assert.AreEqual(Vector2.right, _reader.Move);
            Assert.AreEqual(Vector2.right, lastEvent);

            Release(_keyboard.dKey);
            Assert.AreEqual(Vector2.zero, _reader.Move);
            Assert.AreEqual(Vector2.zero, lastEvent);
        }

        [Test]
        public void Jump_PressAndRelease_RaisesEventsAndTracksHold()
        {
            int pressed = 0;
            int released = 0;
            _reader.JumpPressed += () => pressed++;
            _reader.JumpReleased += () => released++;

            Press(_keyboard.spaceKey);
            Assert.AreEqual(1, pressed);
            Assert.IsTrue(_reader.IsJumpHeld);

            Release(_keyboard.spaceKey);
            Assert.AreEqual(1, released);
            Assert.IsFalse(_reader.IsJumpHeld);
        }

        [TestCase(Key.LeftShift)]
        [TestCase(Key.L)]
        public void Dash_Keys_RaiseDashPressed(Key key)
        {
            int calls = 0;
            _reader.DashPressed += () => calls++;

            PressAndRelease(_keyboard[key]);

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Attack_J_RaisesAttackPressed()
        {
            int calls = 0;
            _reader.AttackPressed += () => calls++;

            PressAndRelease(_keyboard.jKey);

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Pause_Escape_RaisesPausePressed_InGameplay()
        {
            int pause = 0;
            int cancel = 0;
            _reader.PausePressed += () => pause++;
            _reader.CancelPressed += () => cancel++;

            PressAndRelease(_keyboard.escapeKey);

            Assert.AreEqual(1, pause);
            Assert.AreEqual(0, cancel);
        }

        [Test]
        public void EnableUIInput_BlocksGameplay_AndRoutesEscapeToCancel()
        {
            int jumps = 0;
            int pause = 0;
            int cancel = 0;
            _reader.JumpPressed += () => jumps++;
            _reader.PausePressed += () => pause++;
            _reader.CancelPressed += () => cancel++;

            _reader.EnableUIInput();
            PressAndRelease(_keyboard.spaceKey);
            PressAndRelease(_keyboard.escapeKey);

            Assert.IsFalse(_reader.IsGameplayInputEnabled);
            Assert.AreEqual(0, jumps);
            Assert.AreEqual(0, pause);
            Assert.AreEqual(1, cancel);
        }

        [Test]
        public void SwitchingToUI_WhileHoldingMove_ResetsMove()
        {
            Press(_keyboard.aKey);
            Assert.AreEqual(Vector2.left, _reader.Move);

            _reader.EnableUIInput();

            Assert.AreEqual(Vector2.zero, _reader.Move);
        }

        [Test]
        public void DisableAllInput_StopsEverything()
        {
            int jumps = 0;
            _reader.JumpPressed += () => jumps++;

            _reader.DisableAllInput();
            PressAndRelease(_keyboard.spaceKey);

            Assert.AreEqual(0, jumps);
        }

        [Test]
        public void EnableGameplayInput_WithoutAsset_Throws()
        {
            var reader = ScriptableObject.CreateInstance<InputReaderSO>();

            Assert.Throws<InvalidOperationException>(reader.EnableGameplayInput);
            Object.DestroyImmediate(reader);
        }

        private static InputReaderSO CreateReader(InputActionAsset actions)
        {
            var reader = ScriptableObject.CreateInstance<InputReaderSO>();
            var serialized = new SerializedObject(reader);
            serialized.FindProperty("_actions").objectReferenceValue = actions;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return reader;
        }
    }
}
