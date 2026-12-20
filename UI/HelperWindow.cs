using System;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal sealed partial class HelperWindow : IDisposable
    {
        internal readonly HelperConfig Options;
        internal readonly UIFactory UI;
        internal InputField Search;
        internal bool Rebinding;
        private readonly Canvas canvas;
        private readonly CanvasScaler scaler;
        private readonly RectTransform root, frame;
        private readonly Tab[] tabs;
        private readonly string[] names = { "Player", "Inventory", "Friendship", "Bird Day" };
        private readonly string[] icons = { "Ui/common/nature/0", "Ui/common/coin", "Ui/common/heart1", "Ui/common/savingLeaf" };
        private RectTransform modal, tooltip;
        private Text status;
        private string message = "Use the game's Save command to keep your changes.";
        private Vector2 size, relative, bounds;
        private int selected, lastTab, scale, pointerFrame = -1, keyFrame = -1;
        private bool redraw, minimized, dragging;
        private float nextTick;
        private bool Visible => canvas != null && canvas.gameObject.activeSelf;
        private GameObject Focus => EventSystem.current?.currentSelectedGameObject;
        private bool OwnFocus => Focus != null && Focus.transform.IsChildOf(root);
        internal bool BlockPointer => pointerFrame == Time.frameCount || Visible && (dragging || modal != null ||
            RectTransformUtility.RectangleContainsScreenPoint(frame, Input.mousePosition));
        internal bool BlockKeyboard => keyFrame == Time.frameCount || Visible && (modal != null || Rebinding ||
            Search && Input.GetKey(KeyCode.LeftControl) || OwnFocus && Focus.GetComponent<InputField>() != null);

        internal HelperWindow(HelperConfig options)
        {
            Options = options;
            var go = new GameObject("Volcano Princess Helper", typeof(RectTransform), typeof(Canvas));
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(false);
            root = (RectTransform)go.transform;
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            UI = new UIFactory(this);
            frame = UI.Box(root, "Helper", 0, 0, 920, 680);
            UI.Paint(frame, UI.Theme.Frame);
            frame.gameObject.AddComponent<RectMask2D>();
            tabs = new Tab[] { new PlayerTab(this), new InventoryTab(this), new FriendshipTab(this), new OptionsTab(this, true), new OptionsTab(this, false) };
            selected = lastTab = options.RememberTab.Value ? Mathf.Clamp(options.LastTab.Value, 0, 3) : 0;
            relative = options.Position.Value ? new Vector2(options.X.Value, options.Y.Value) : Vector2.one * .5f;
            size = options.Size.Value ? new Vector2(options.Width.Value, options.Height.Value) : new Vector2(920, 680);
        }

        private void Layout()
        {
            scale = Options.Scale.Value;
            // Expand preserves both minima even on portrait and ultrawide displays.
            var reference = new Vector2(1920, 1080) * (100f / scale);
            scaler.referenceResolution = reference;
            float factor = Mathf.Min(Screen.width / reference.x, Screen.height / reference.y);
            bounds = new Vector2(Screen.width, Screen.height) / Mathf.Max(.001f, factor);
            size.x = Mathf.Clamp(float.IsNaN(size.x) ? 920 : size.x, 680, Mathf.Min(1790, bounds.x * .95f));
            size.y = Mathf.Clamp(float.IsNaN(size.y) ? 680 : size.y, 460, Mathf.Min(1050, bounds.y * .95f));
            if (float.IsNaN(relative.x) || float.IsNaN(relative.y)) relative = Vector2.one * .5f;
            frame.sizeDelta = minimized ? new Vector2(470, 72) : size;
            Move(Vector2.Scale(relative, bounds - frame.sizeDelta));
        }

        private void Move(Vector2 pos)
        {
            var free = bounds - frame.sizeDelta;
            pos = Vector2.Max(Vector2.zero, Vector2.Min(pos, free));
            frame.anchoredPosition = new Vector2(pos.x, -pos.y);
            relative = new Vector2(pos.x / free.x, pos.y / free.y);
        }

        internal void SaveLayout()
        {
            if (Options.Position.Value) { Options.X.Value = relative.x; Options.Y.Value = relative.y; }
            if (Options.Size.Value) { Options.Width.Value = size.x; Options.Height.Value = size.y; }
        }

        internal void ResetLayout()
        {
            Options.Scale.Value = 100;
            relative = Vector2.one * .5f;
            size = new Vector2(920, 680);
            Layout();
            SaveLayout();
            Redraw();
        }

        internal void Toggle()
        {
            if (Visible)
            {
                if (BlockPointer) pointerFrame = Time.frameCount;
                if (BlockKeyboard) keyFrame = Time.frameCount;
                CloseModal();
                ShowTip(null);
                if (OwnFocus) EventSystem.current.SetSelectedGameObject(null);
                dragging = Rebinding = false;
                canvas.gameObject.SetActive(false);
                return;
            }
            minimized = false;
            Layout();
            canvas.gameObject.SetActive(true);
            Redraw();
        }

        internal void Status(string text)
        {
            message = text;
            if (status) status.text = text;
        }

        internal void Redraw() => redraw = true;

        internal void Run(Action action)
        {
            if (!Visible || !GameState.Ready) return;
            try { action(); }
            catch (Exception e)
            {
                Status("Action failed. Check the BepInEx log before retrying.");
                Plugin.Instance.LogWarning(e.ToString());
            }
        }

        private void Select(int index)
        {
            Rebinding = minimized = false;
            selected = index;
            if (index < 4)
            {
                lastTab = index;
                if (Options.RememberTab.Value) Options.LastTab.Value = index;
            }
            Redraw();
            if (Options.Sound.Value && AudioSys.Instan != null) AudioSys.Instan.PlaySound(58);
        }

        private void Collapse()
        {
            minimized = !minimized;
            Rebinding = false;
            Redraw();
        }

        private void Draw()
        {
            redraw = false;
            ShowTip(null);
            Search = null;
            if (OwnFocus) EventSystem.current.SetSelectedGameObject(null);
            UI.Clear(frame);
            Layout();
            float w = frame.sizeDelta.x, h = frame.sizeDelta.y;
            var title = UI.Box(frame, "Drag", 10, 10, w - 20, 52);
            UI.Paint(title, UI.Theme.Wood);
            title.gameObject.AddComponent<WindowHandle>().Init(this, false);
            UI.Icon(title, "Ui/common/savingLeaf", 13, 6, 40, 40);
            var text = UI.Label(title, Plugin.PluginName, 58, 0, w - 230, 52, 26);
            text.fontStyle = FontStyle.Bold;
            text.color = HelperTheme.Cream;
            UI.Tip(UI.Button(title, selected == 4 ? "Back" : "Settings", w - 190, 8, 78, 36,
                () => Select(selected == 4 ? lastTab : 4)), "Panel preferences and hotkey");
            UI.Button(title, minimized ? "+" : "–", w - 107, 8, 36, 36, Collapse);
            UI.Button(title, "×", w - 66, 8, 36, 36, Toggle);
            if (minimized) return;
            float pitch = (w - 34) / 4;
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var button = UI.Button(frame, names[i], 20 + pitch * i, 68, pitch - 6, 40, () => Select(index), i == selected, true);
                var icon = UI.Icon((RectTransform)button.transform, icons[i], 18, 8, 24, 24);
                if (icon && i == 2) icon.color = new Color32(242, 95, 69, 255);
            }
            var body = UI.Box(frame, "Page", 20, 117, w - 40, h - 160);
            status = UI.Label(frame, message, 23, h - 41, w - 152, 30, 16);
            UI.Label(frame, "v" + Plugin.PluginVersion, w - 114, h - 41, 74, 30, 15, true);
            var grip = UI.Box(frame, "Resize", w - 41, h - 41, 33, 33);
            UI.Paint(grip, UI.Theme.Button);
            for (int i = 0; i < 3; i++)
            {
                var line = UI.Box(grip, "Notch", 6 + 5 * i, 20 + 2 * i, 20 - 4 * i, 2);
                line.localRotation = Quaternion.Euler(0, 0, 45);
                var ink = UI.Paint(line, null);
                ink.color = HelperTheme.Ink;
                ink.raycastTarget = false;
            }
            grip.gameObject.AddComponent<WindowHandle>().Init(this, true);
            Run(() => tabs[selected].Draw(body, w - 40, h - 160));
        }
    }
}