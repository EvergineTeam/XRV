// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Common.Attributes;
using Evergine.Components.Graphics3D;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Services;
using Evergine.Mathematics;
using Evergine.MRTK.Effects;
using Evergine.MRTK.Input;
using Evergine.Xrv.Core;
using Evergine.Xrv.Core.Themes;

namespace Evergine.Xrv.Ruler
{
    /// <summary>
    /// Manage the ruler handlers.
    /// </summary>
    public class RulerHandlerBehavior : Component, IMixedRealityPointerHandler, IMixedRealityTouchHandler
    {
        private PointerGrabPoint currentGrabPoint;
        private Vector3 initialOffset;

        private Material idle;
        private Material grabbed;
        private Material selected;

        private bool touched;

        [BindService]
        private AssetsService assetsService = null;

        [BindComponent]
        private Transform3D transform = null;

        [BindComponent]
        private MaterialComponent materialComponent = null;

        [BindService]
        private XrvService xrvService = null;

        /// <summary>
        /// Gets handle transform component.
        /// </summary>
        [IgnoreEvergine]
        [DontRenderProperty]
        public Transform3D HandleTransform { get => this.transform; }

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

            if (this.currentGrabPoint == null)
            {
                if (eventData.GetTarget() == this.Owner)
                {
                    // The grab point follows the hand (near) or stays on the ray (far), as the old cursors.
                    this.currentGrabPoint = new PointerGrabPoint(eventData.Pointer);
                    this.initialOffset = this.transform.Position - this.currentGrabPoint.Current;
                    this.materialComponent.Material = this.grabbed;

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

            if (this.currentGrabPoint?.Pointer == eventData.Pointer)
            {
                this.transform.Position = this.currentGrabPoint.Current + this.initialOffset;
                this.materialComponent.Material = this.grabbed;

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
                this.materialComponent.Material = this.touched ? this.selected : this.idle;
                eventData.Use();
            }
        }

        /// <inheritdoc/>
        public void OnTouchCompleted(HandTrackingInputEventData eventData)
        {
            this.materialComponent.Material = this.idle;
            this.touched = false;
        }

        /// <inheritdoc/>
        public void OnTouchStarted(HandTrackingInputEventData eventData)
        {
            this.materialComponent.Material = this.selected;
            this.touched = true;
        }

        /// <inheritdoc/>
        public void OnTouchUpdated(HandTrackingInputEventData eventData)
        {
        }

        /// <inheritdoc/>
        protected override bool OnAttached()
        {
            var result = base.OnAttached();

            this.idle = this.assetsService.Load<Material>(RulerResourceIDs.Materials.HandleIdle);
            this.selected = this.assetsService.Load<Material>(RulerResourceIDs.Materials.HandleSelected);
            this.grabbed = this.assetsService.Load<Material>(RulerResourceIDs.Materials.HandleGrabbed);

            // The MRTK near pointers only touch touchables and grab grabbables.
            if (result && !Application.Current.IsEditor)
            {
                if (this.Owner.FindComponent<NearInteractionTouchableVolume>(isExactType: false) == null)
                {
                    this.Owner.AddComponent(new NearInteractionTouchableVolume());
                }

                if (this.Owner.FindComponent<NearInteractionGrabbable>(isExactType: false) == null)
                {
                    this.Owner.AddComponent(new NearInteractionGrabbable());
                }
            }

            return result;
        }

        /// <inheritdoc/>
        protected override void OnActivated()
        {
            base.OnActivated();

            if (this.xrvService?.ThemesSystem != null)
            {
                this.RefreshThemeDependantElements(this.xrvService.ThemesSystem.CurrentTheme);
                this.xrvService.ThemesSystem.ThemeUpdated += this.ThemesSystem_ThemeUpdated;
            }
        }

        /// <inheritdoc/>
        protected override void OnDeactivated()
        {
            base.OnDeactivated();

            if (this.xrvService?.ThemesSystem != null)
            {
                this.xrvService.ThemesSystem.ThemeUpdated -= this.ThemesSystem_ThemeUpdated;
            }
        }

        private void ThemesSystem_ThemeUpdated(object sender, ThemeUpdatedEventArgs args)
        {
            if (args.IsNewThemeInstance)
            {
                this.RefreshThemeDependantElements(args.Theme);
                return;
            }

            switch (args.UpdatedColor)
            {
                case ThemeColor.PrimaryColor3:
                    this.OnPrimaryColor3Updated(args.Theme);
                    break;
                case ThemeColor.SecondaryColor2:
                    this.OnSecondaryControl2Updated(args.Theme);
                    break;
                default:
                    break;
            }
        }

        private void RefreshThemeDependantElements(Theme theme)
        {
            this.OnPrimaryColor3Updated(theme);
            this.OnSecondaryControl2Updated(theme);
        }

        private void OnPrimaryColor3Updated(Theme theme)
        {
            var holoGraphic = new HoloGraphic(this.idle);
            holoGraphic.Albedo = theme.PrimaryColor3;
            holoGraphic = new HoloGraphic(this.grabbed);
            holoGraphic.Albedo = theme.PrimaryColor3;
        }

        private void OnSecondaryControl2Updated(Theme theme)
        {
            var holoGraphic = new HoloGraphic(this.selected);
            holoGraphic.Albedo = theme.SecondaryColor2;
        }
    }
}
