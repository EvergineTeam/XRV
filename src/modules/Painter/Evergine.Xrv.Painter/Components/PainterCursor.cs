// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Common.Attributes;
using Evergine.Common.Graphics;
using Evergine.Components.Graphics3D;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.XR;
using Evergine.Framework.XR.TrackedDevices;
using Evergine.Mathematics;
using Evergine.MRTK.Effects;
using Evergine.MRTK.Input;
using Evergine.Xrv.Core;
using Evergine.Xrv.Core.Utils;
using System;

namespace Evergine.Xrv.Painter.Components
{
    /// <summary>
    /// Moves and update position for painter cursor.
    /// </summary>
    [AllowMultipleInstances]
    public class PainterCursor : Behavior
    {
        internal const int RemoveCursorScaleFactor = 2;

        [BindComponent]
        private PainterManager manager = null;

        [BindService]
        private XrvService xrvService = null;

        private MixedRealityInputSystem inputSystem;
        private Vector3 lastPosition;
        private TimeSpan current;
        private TimeSpan betweenUpdate = TimeSpan.Zero;
        private float updateTime = 0.03f;
        private HoloGraphic pointerMaterial;
        private Transform3D pointerTransform;
        private XRTrackedDeviceType type;
        private XRHandedness hand;
        private CursorMaterialAssignation cursorMaterialAssignation;
        private bool wasDoingPichBefore;

        /// <summary>
        /// Gets or sets update time.
        /// </summary>
        public float UpdateTime
        {
            get => this.updateTime;
            set
            {
                this.updateTime = value;
                this.betweenUpdate = TimeSpan.FromSeconds(this.updateTime);
            }
        }

        /// <summary>
        /// Gets or sets pointer.
        /// </summary>
        [IgnoreEvergine]
        public Entity Pointer { get; set; }

        /// <summary>
        /// Gets or sets type.
        /// </summary>
        public XRTrackedDeviceType Type
        {
            get => this.type;
            set => this.type = value;
        }

        /// <summary>
        /// Gets or sets hand.
        /// </summary>
        public XRHandedness Hand
        {
            get => this.hand;
            set => this.hand = value;
        }

        /// <summary>
        /// Gets or sets min Alpha.
        /// </summary>
        public float MinAlpha { get; set; } = 0.5f;

        /// <summary>
        /// Gets or sets min Alpha.
        /// </summary>
        public float PositionDelta { get; set; } = 0.005f;

        /// <inheritdoc/>
        protected override bool OnAttached()
        {
            if (!base.OnAttached())
            {
                return false;
            }

            if (Application.Current.IsEditor)
            {
                return true;
            }

            this.Pointer.IsEnabled = false;
            this.inputSystem = this.Managers.FindManager<MixedRealityInputSystem>();
            this.pointerTransform = this.Pointer.FindComponent<Transform3D>();
            this.cursorMaterialAssignation = this.Pointer.FindComponentInChildren<CursorMaterialAssignation>();
            if (this.cursorMaterialAssignation != null)
            {
                this.cursorMaterialAssignation.MaterialUpdated += this.CursorMaterialAssignation_MaterialUpdated;
            }

            return true;
        }

        /// <inheritdoc/>
        protected override void OnDetached()
        {
            base.OnDetached();

            if (this.cursorMaterialAssignation != null)
            {
                this.cursorMaterialAssignation.MaterialUpdated -= this.CursorMaterialAssignation_MaterialUpdated;
            }
        }

        /// <inheritdoc/>
        protected override void OnActivated()
        {
            base.OnActivated();
            if (Application.Current.IsEditor)
            {
                return;
            }

            var mode = this.manager.Mode;
            this.Pointer.IsEnabled = mode == PainterModes.Hand ? false : true;
            this.manager.ModeChanged += this.Manager_ModeChanged;
        }

        /// <inheritdoc/>
        protected override void OnDeactivated()
        {
            base.OnDeactivated();
            if (Application.Current.IsEditor)
            {
                return;
            }

            this.Pointer.IsEnabled = false;

            this.manager.ModeChanged -= this.Manager_ModeChanged;
        }

        /// <inheritdoc/>
        protected override void Update(TimeSpan gameTime)
        {
            // The painter cursor follows the near interaction point (index tip or controller tip) of the tracked controller.
            var controller = this.FindController();
            Vector3 position = default;
            bool isPointerEnabled = controller != null && controller.TryGetNearInteractionPoint(out position);
            this.Pointer.IsEnabled = isPointerEnabled && this.manager.Mode != PainterModes.Hand;

            if (!isPointerEnabled)
            {
                if (this.wasDoingPichBefore)
                {
                    this.manager.EndPaint(this.hand);
                }

                this.wasDoingPichBefore = false;
                this.current = TimeSpan.Zero;
                return;
            }

            this.current += gameTime;
            this.pointerTransform.Position = position;
            bool isPinching = controller.IsSelectPressed();

            // we need to update opacity for both paint and erase modes
            if (this.pointerMaterial != null)
            {
                this.pointerMaterial.Parameters_Alpha = isPinching ? 1f : this.MinAlpha;
            }

            // Pinch up
            if (this.manager.Mode != PainterModes.Painter && this.manager.Mode != PainterModes.Eraser)
            {
                this.wasDoingPichBefore = false;
                return;
            }

            /*
             * For some weird reason, it seems that we can't trust in cursor.PreviousPinch
             * as it's not always updated on time. I found a case that I was able to easily reproduce
             * (hiding one of the hands from device sensors) where that value remains as true
             * even if pinch gesture is physically stopped and done again. Maybe some kind of weird issue
             * with current implementation of rays and pinch update? Anyways, this is why we are storing
             * now our own value in wasDoingPichBefore field.
             */
            if (isPinching && !this.wasDoingPichBefore)
            {
                // Begin down
                this.manager.EndPaint(this.hand);
                this.DoAction(position);
                this.current = TimeSpan.Zero;
            }
            else if (isPinching && this.wasDoingPichBefore)
            {
                // Pinch drag
                if (this.current > this.betweenUpdate)
                {
                    if (Vector3.Distance(this.lastPosition, position) > this.PositionDelta)
                    {
                        this.DoAction(position);
                    }

                    this.current = TimeSpan.Zero;
                }
            }
            else if (!isPinching && this.wasDoingPichBefore)
            {
                // Pinch up
                this.manager.EndPaint(this.hand);
            }

            this.wasDoingPichBefore = isPinching;
        }

        private void Manager_ModeChanged(object sender, PainterModes mode)
        {
            this.Pointer.IsEnabled = mode != PainterModes.Hand;
            this.pointerMaterial.Albedo = this.GetPointerColorByMode(mode);
            this.pointerTransform.LocalScale = mode == PainterModes.Eraser
                ? Vector3.One * RemoveCursorScaleFactor : Vector3.One;
        }

        private Color GetPointerColorByMode(PainterModes mode)
        {
            var theme = this.xrvService.ThemesSystem.CurrentTheme;
            return mode == PainterModes.Painter ? theme.PrimaryColor3 : theme.SecondaryColor3;
        }

        private void DoAction(Vector3 position)
        {
            var mode = this.manager.Mode;
            if (mode == PainterModes.Painter)
            {
                this.manager.DoPaint(position, this.hand);
            }
            else if (mode == PainterModes.Eraser)
            {
                this.manager.DoErase(position);
            }

            this.lastPosition = position;
        }

        private IMixedRealityController FindController()
        {
            if (this.inputSystem == null)
            {
                return null;
            }

            var handedness = this.hand.ToHandedness();
            foreach (var controller in this.inputSystem.DetectedControllers)
            {
                bool isHand = controller is IMixedRealityHand;
                if (controller.ControllerHandedness == handedness &&
                    controller.TrackingState == TrackingState.Tracked &&
                    isHand == (this.type == XRTrackedDeviceType.Hand))
                {
                    return controller;
                }
            }

            return null;
        }

        private void CursorMaterialAssignation_MaterialUpdated(object sender, EventArgs e)
        {
            this.pointerMaterial = new HoloGraphic(this.Pointer.FindComponentInChildren<MaterialComponent>().Material);
            this.pointerMaterial.Albedo = this.GetPointerColorByMode(this.manager.Mode);
            this.pointerMaterial.Parameters_Alpha = this.MinAlpha;
        }
    }
}
