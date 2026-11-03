// Copyright © Plain Concepts S.L.U. All rights reserved. Use is subject to license terms.

using Evergine.Framework.XR;
using Evergine.Mathematics;
using Evergine.MRTK.Input;

namespace Evergine.Xrv.Core.Utils
{
    /// <summary>
    /// Helpers to query the controllers and pointers of the MRTK input system out of its events.
    /// </summary>
    public static class InputSystemHelper
    {
        /// <summary>
        /// Finds a tracked controller (hand or motion controller) of the given handedness.
        /// </summary>
        /// <param name="inputSystem">The input system.</param>
        /// <param name="handedness">Controller handedness.</param>
        /// <returns>The controller, or null.</returns>
        public static IMixedRealityController FindController(this MixedRealityInputSystem inputSystem, XRHandedness handedness)
        {
            var target = handedness.ToHandedness();
            if (inputSystem == null || target == Handedness.None)
            {
                return null;
            }

            IMixedRealityController found = null;
            foreach (var controller in inputSystem.DetectedControllers)
            {
                if (controller.ControllerHandedness == target && controller.TrackingState == TrackingState.Tracked)
                {
                    // Prefer hands, as the old touch cursors did.
                    if (controller is IMixedRealityHand)
                    {
                        return controller;
                    }

                    found ??= controller;
                }
            }

            return found;
        }

        /// <summary>
        /// Gets whether the select action of a controller is pressed: the pinch of a hand or the trigger of a motion controller.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <returns>True when the select action is pressed.</returns>
        public static bool IsSelectPressed(this IMixedRealityController controller)
        {
            var interactions = controller?.Interactions;
            for (int i = 0; interactions != null && i < interactions.Length; i++)
            {
                var interaction = interactions[i];
                if (interaction.MixedRealityInputAction == MixedRealityInputActions.Select && interaction.BoolData)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets whether a pointer is pressed (select or grab).
        /// </summary>
        /// <param name="pointer">The pointer.</param>
        /// <returns>True when the pointer is pressed.</returns>
        public static bool IsPressed(this IMixedRealityPointer pointer) =>
            pointer is BaseControllerPointer controllerPointer
                ? controllerPointer.IsSelectPressed || controllerPointer.IsGrabPressed
                : pointer?.Controller.IsSelectPressed() ?? false;

        /// <summary>
        /// Gets the near interaction point of a controller: the poke pointer, at the index tip of a hand or the tip of a
        /// motion controller.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="position">The near interaction point.</param>
        /// <returns>True when the controller has a poke pointer.</returns>
        public static bool TryGetNearInteractionPoint(this IMixedRealityController controller, out Vector3 position)
        {
            var pointers = controller?.InputSource?.Pointers;
            for (int i = 0; pointers != null && i < pointers.Length; i++)
            {
                if (pointers[i] is PokePointer poke)
                {
                    position = poke.Position;
                    return true;
                }
            }

            position = default;
            return false;
        }
    }
}
