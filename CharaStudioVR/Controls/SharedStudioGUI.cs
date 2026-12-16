using System.Collections.Generic;
using KK_VR.Util;
using UnityEngine;
using VRGIN.Core;
using VRGIN.Visuals;

namespace KK_VR.Controls
{
    // Shared by the two Hand Tools; no individual tool owns the window.
    internal static class SharedStudioGUI
    {
        private static readonly HashSet<GripMoveStudioNEOV2Tool> users = new HashSet<GripMoveStudioNEOV2Tool>();
        private static readonly HashSet<GripMoveStudioNEOV2Tool> activeHands = new HashSet<GripMoveStudioNEOV2Tool>();
        private static GUIQuad gui;
        private static bool visible = true;
        private static bool positioned;

        public static void Register(GripMoveStudioNEOV2Tool hand)
        {
            users.Add(hand);
        }

        public static void Unregister(GripMoveStudioNEOV2Tool hand)
        {
            activeHands.Remove(hand);
            users.Remove(hand);
            if (users.Count == 0)
            {
                if (gui)
                {
                    gui.gameObject.SetActive(false);
                    Object.Destroy(gui.gameObject);
                }
                gui = null;
                visible = true;
                positioned = false;
            }
            else
                UpdateVisibility();
        }

        public static void SetHandActive(GripMoveStudioNEOV2Tool hand, bool active)
        {
            if (!users.Contains(hand)) return;
            if (active)
            {
                activeHands.Add(hand);
                if (!gui)
                {
                    gui = GUIQuad.Create(null);
                    gui.gameObject.AddComponent<MoveableGUIObject>();
                    gui.gameObject.AddComponent<BoxCollider>();
                    gui.IsOwned = true;
                    gui.transform.SetParent(VR.Camera.SteamCam.origin, false);
                    positioned = false;
                }
                if (!positioned) ResetPosition(hand.transform);
            }
            else
                activeHands.Remove(hand);
            UpdateVisibility();
        }

        public static void ToggleVisibility(Transform controller)
        {
            if (!visible)
                Recall(controller);
            else
            {
                visible = false;
                UpdateVisibility();
            }
        }

        public static void Recall(Transform controller)
        {
            if (!gui) return;
            ResetPosition(controller);
            visible = true;
            UpdateVisibility();
        }

        private static void UpdateVisibility()
        {
            if (gui) gui.gameObject.SetActive(visible && activeHands.Count > 0);
        }

        public static void ResetPosition(Transform controller)
        {
            if (!gui) return;
            var head = VR.Camera.Head;
            gui.transform.SetParent(controller, false);
            gui.transform.localScale = Vector3.one * 0.4f;
            if (head != null)
            {
                gui.transform.position = head.TransformPoint(new Vector3(0f, 0f, 0.3f));
                gui.transform.rotation = Quaternion.LookRotation(head.TransformVector(Vector3.forward));
            }
            else
            {
                gui.transform.localPosition = new Vector3(0f, 0.05f, -0.06f);
                gui.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            gui.transform.SetParent(VR.Camera.SteamCam.origin, true);
            gui.UpdateAspect();
            positioned = true;
        }
    }
}
