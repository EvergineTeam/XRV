// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Services;
using Evergine.Mathematics;
using Evergine.MRTK.Input;
using System;
using System.Diagnostics;
using Evergine.Xrv.AudioNotes.Messages;
using Evergine.Xrv.Core;

namespace Evergine.Xrv.AudioNotes
{
    /// <summary>
    /// Audio note anchor handler.
    /// </summary>
    public class AudioNoteAnchorHandler : Component, IMixedRealityPointerHandler, IMixedRealityTouchHandler
    {
        /// <summary>
        /// Xrv service.
        /// </summary>
        [BindService]
        protected XrvService xrvService;

        /// <summary>
        /// Assets service.
        /// </summary>
        [BindService]
        protected AssetsService assetsService;

        /// <summary>
        /// Assets service.
        /// </summary>
        [BindComponent]
        protected Transform3D transform;

        /// <summary>
        /// Audio note anchor.
        /// </summary>
        [BindComponent]
        protected AudioNoteAnchor anchor;

        /// <summary>
        /// Tap detector.
        /// </summary>
        [BindComponent]
        protected TapDetector tapDetector;

        private PointerGrabPoint currentGrabPoint;
        private Vector3 initialOffset;
        private bool touched;
        private Stopwatch clickWatch;
        private TimeSpan tapTime = TimeSpan.FromSeconds(0.4f);

        /// <inheritdoc/>
        public void OnPointerClicked(MixedRealityPointerEventData eventData)
        {
        }

        /// <inheritdoc/>
        public void OnPointerDown(MixedRealityPointerEventData eventData)
        {
            if (eventData.Used)
            {
                return;
            }

            this.clickWatch = Stopwatch.StartNew();

            if (this.currentGrabPoint == null)
            {
                if (eventData.GetTarget() == this.Owner)
                {
                    // The grab point follows the hand (near) or stays on the ray (far), as the old cursors.
                    this.currentGrabPoint = new PointerGrabPoint(eventData.Pointer);
                    this.initialOffset = this.transform.Position - this.currentGrabPoint.Current;
                    this.anchor.UpdateVisualState(AudioNoteAnchorVisual.Grabbed);

                    eventData.Use();
                }
            }
        }

        /// <inheritdoc/>
        public void OnPointerDragged(MixedRealityPointerEventData eventData)
        {
            if (eventData.Used)
            {
                return;
            }

            if (this.clickWatch.Elapsed < this.tapTime)
            {
                return;
            }

            this.clickWatch.Stop();

            if (this.currentGrabPoint?.Pointer == eventData.Pointer)
            {
                this.transform.Position = this.currentGrabPoint.Current + this.initialOffset;

                eventData.Use();
            }
        }

        /// <inheritdoc/>
        public void OnPointerUp(MixedRealityPointerEventData eventData)
        {
            if (eventData.Used)
            {
                return;
            }

            if (this.currentGrabPoint?.Pointer == eventData.Pointer)
            {
                this.currentGrabPoint = null;

                this.anchor.UpdateVisualState(this.touched ? AudioNoteAnchorVisual.Grabbed : AudioNoteAnchorVisual.Idle);
                eventData.Use();
            }
        }

        /// <inheritdoc/>
        public void OnTouchCompleted(HandTrackingInputEventData eventData)
        {
            this.anchor.UpdateVisualState(this.anchor.IsSelected ? AudioNoteAnchorVisual.Selected : AudioNoteAnchorVisual.Idle);
            this.touched = false;
        }

        /// <inheritdoc/>
        public void OnTouchStarted(HandTrackingInputEventData eventData)
        {
            this.anchor.UpdateVisualState(AudioNoteAnchorVisual.Grabbed);
            this.touched = true;
        }

        /// <inheritdoc/>
        public void OnTouchUpdated(HandTrackingInputEventData eventData)
        {
        }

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

            // The MRTK near pointers only touch touchables and grab grabbables.
            if (this.Owner.FindComponent<NearInteractionTouchableVolume>(isExactType: false) == null)
            {
                this.Owner.AddComponent(new NearInteractionTouchableVolume());
            }

            if (this.Owner.FindComponent<NearInteractionGrabbable>(isExactType: false) == null)
            {
                this.Owner.AddComponent(new NearInteractionGrabbable());
            }

            this.tapDetector.OnTap += this.Handler_OnClick;
            return true;
        }

        private void Handler_OnClick(object sender, EventArgs e)
        {
            this.xrvService.Services.Messaging.Publish(new AudioAnchorSelectedMessage()
            {
                Anchor = this.anchor,
            });
        }
    }
}
