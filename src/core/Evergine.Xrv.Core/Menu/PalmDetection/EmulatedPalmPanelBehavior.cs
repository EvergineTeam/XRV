// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Common.Input;
using Evergine.Common.Input.Keyboard;
using Evergine.Framework;
using Evergine.Framework.Services;
using Evergine.Framework.XR;
using Evergine.Mathematics;
using Evergine.MRTK.Input;
using Evergine.Xrv.Core.Utils;
using System.Collections.Generic;
using System.Linq;

namespace Evergine.Xrv.Core.Menu.PalmDetection
{
    /// <summary>
    /// Emulates palm panel for platforms like Windows, where users do not use their
    /// hands to load hand menu. It uses the hands simulated by the MRTK <see cref="InputSimulationService"/>.
    /// </summary>
    public class EmulatedPalmPanelBehavior : PalmPanelBehaviorBase
    {
        private List<HandInfo> emulatedHandInfos;

        private bool isActiveHandDirty;

        private HandInfo activeHand;

        private MixedRealityInputSystem inputSystem;

        [BindService]
        private GraphicsPresenter graphicsPresenter = null;

        /// <inheritdoc/>
        public override XRHandedness ActiveHandedness => this.activeHand?.Handedness ?? XRHandedness.Undefined;

        /// <summary>
        /// Gets or sets keyboard key to simulate palm twist.
        /// </summary>
        public Keys ToggleHandKey { get; set; } = Keys.M;

        /// <inheritdoc/>
        protected override bool OnAttached()
        {
            if (!base.OnAttached())
            {
                return false;
            }

            this.emulatedHandInfos = new List<HandInfo>();
            this.inputSystem = this.Managers.FindManager<MixedRealityInputSystem>();
            var simulation = this.inputSystem?.GetDeviceManager<InputSimulationService>();
            if (simulation != null)
            {
                this.emulatedHandInfos.Add(new HandInfo() { Handedness = XRHandedness.LeftHand, Key = simulation.LeftControllerManipulationKey });
                this.emulatedHandInfos.Add(new HandInfo() { Handedness = XRHandedness.RightHand, Key = simulation.RightControllerManipulationKey });
            }

            return true;
        }

        /// <inheritdoc/>
        protected override void Prepare()
        {
            // Read menu key
            var keyboardDispatcher = this.graphicsPresenter.FocusedDisplay.KeyboardDispatcher;
            foreach (var hand in this.emulatedHandInfos)
            {
                if (keyboardDispatcher.IsKeyDown(hand.Key) &&
                    keyboardDispatcher.ReadKeyState(this.ToggleHandKey) == ButtonState.Pressing)
                {
                    this.isActiveHandDirty = true;
                    hand.IsPalmUp = !hand.IsPalmUp;
                }

                // The panel stays where the hand was last seen, as it did with the old emulated cursors.
                if (this.inputSystem.FindController(hand.Handedness) is IMixedRealityHand simulatedHand &&
                    simulatedHand.TryGetJoint(TrackedHandJoint.Palm, out var palm))
                {
                    hand.Position = palm.Position;
                }
            }
        }

        /// <inheritdoc/>
        protected override bool GetNewPalmUp()
        {
            this.RefreshActiveHand();
            return this.activeHand != null;
        }

        /// <inheritdoc/>
        protected override Vector3? GetAnchorPoint()
        {
            return this.activeHand?.Position;
        }

        private void RefreshActiveHand()
        {
            if (this.isActiveHandDirty)
            {
                this.isActiveHandDirty = false;
                if (this.activeHand == null ||
                    !this.activeHand.IsPalmUp)
                {
                    this.activeHand = this.emulatedHandInfos.FirstOrDefault(c => c.IsPalmUp && (this.Handedness == XRHandedness.Undefined || this.Handedness == c.Handedness));
                }
            }
        }

        private class HandInfo
        {
            public Keys Key;

            public XRHandedness Handedness;

            public Vector3? Position;

            public bool IsPalmUp;
        }
    }
}
