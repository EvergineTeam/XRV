// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Components.XR;
using Evergine.Framework;
using Evergine.Framework.Services;
using Evergine.Framework.XR.TrackedDevices;
using Evergine.MRTK.Input;
using System;

namespace Evergine.Xrv.Core.Networking.Participants
{
    internal class XRTrackableControllerObserver : XRTrackableObserver
    {
        private const int DeviceLookupInterval = 60;

        [BindComponent]
        private TrackXRController xrController = null;

        [BindService(isRequired: false)]
        private XRPlatform xrPlatform = null;

        private XRTrackedDevice handDevice;
        private int framesToLookup;

        protected override void OnDeactivated()
        {
            base.OnDeactivated();
            this.handDevice = null;
        }

        protected override void Update(TimeSpan gameTime)
        {
            var state = this.xrController.ControllerState;

            // Some runtimes (Android XR) bind the tracked hands to a controller profile, so a controller is also
            // reported at the hand. It is not shared with the other participants while that hand is tracked.
            bool isConnected = state.IsConnected && !this.IsHandTracked();
            this.UpdatePoseInfo(this.xrController.LocalPose, isConnected);
        }

        private bool IsHandTracked()
        {
            var inputTracking = this.xrPlatform?.InputTracking;
            if (inputTracking == null)
            {
                return false;
            }

            // The device lookup allocates, so a missing hand device is only looked up periodically.
            if (this.handDevice == null && --this.framesToLookup <= 0)
            {
                this.framesToLookup = DeviceLookupInterval;
                this.handDevice = inputTracking.GetDeviceByTypeAndHandedness(XRTrackedDeviceType.Hand, this.xrController.Handedness);
            }

            return XRDeviceManager.IsHandTracked(this.handDevice);
        }
    }
}
