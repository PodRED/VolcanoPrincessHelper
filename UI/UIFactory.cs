using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal abstract class Tab
    {
        protected readonly HelperWindow W;
        protected UIFactory UI => W.UI;
        protected Tab(HelperWindow window) { W = window; }
        internal abstract void Draw(RectTransform root, float width, float height);
        internal virtual void Tick() { }
    }

    internal sealed class UIFactory
    {
        internal readonly HelperTheme Theme;
        private readonly HelperWindow window;
        internal UIFactory(HelperWindow owner)
        {
            window = owner;
            Theme = new HelperTheme(owner.Options);
        }

        internal RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        internal void Clear(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; --i)
            {
                var child = parent.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        internal Image Paint(RectTransform rect, Sprite sprite)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            return image;
        }

        internal RectTransform Panel(RectTransform parent, float x, float y, float w, float h)
        {
            var panel = Box(parent, "Parchment", x, y, w, h);
            Paint(panel, Theme.Paper);
            return panel;
        }

        internal Image Icon(RectTransform parent, string resourcePath, float x, float y, float w, float h)
        {
            var sprite = Theme.Asset(resourcePath);
            if (!sprite) return null;
            var icon = Paint(Box(parent, "Icon", x, y, w, h), sprite);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        internal Text Label(RectTransform parent, string text, float x, float y, float w, float h, int size = 19, bool center = false)
        {
            var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            label.font = Theme.Font;
            label.fontSize = size;
            label.resizeTextMinSize = Math.Min(size, 12);
            label.resizeTextMaxSize = size;
            label.resizeTextForBestFit = true;
            label.color = HelperTheme.Ink;
            label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.text = text;
            return label;
        }

        internal Button Button(RectTransform parent, string text, float x, float y, float w, float h, Action click, bool active = false, bool tab = false)
        {
            var box = Box(parent, text, x, y, w, h);
            var native = tab && !active ? Theme.Asset("Ui/common/choice/btnBg1") : null;
            var image = Paint(box, active ? Theme.Wood : native ? native : Theme.Button);
            var b = box.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = b.colors;
            colors.colorMultiplier = 1.12f;
            colors.normalColor = colors.selectedColor = new Color(.89f, .89f, .89f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.84f, .73f, .65f);
            colors.fadeDuration = .07f;
            b.colors = colors;
            float left = tab ? 43 : 5;
            var title = Label(box, text, left, (h - 25) / 2, w - left - (tab ? 16 : 5), 25, 18, true);
            title.fontStyle = FontStyle.Bold;
            if (active || native) title.color = HelperTheme.Cream;
            b.onClick.AddListener(() => window.Run(click));
            return b;
        }

        internal InputField Input(RectTransform parent, string initial, float x, float y, float w, float h,
            bool numeric = false, Action<string> changed = null, Action<string> submit = null)
        {
            var box = Box(parent, "Edit", x, y, w, h);
            var bg = Paint(box, Theme.Well);
            var text = Label(box, "", 7, 2, w - 14, h - 4, 18);
            text.resizeTextForBestFit = false;
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = text;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.characterLimit = numeric ? 10 : 100;
            if (numeric) field.contentType = InputField.ContentType.IntegerNumber;
            field.text = initial;
            if (changed != null) field.onValueChanged.AddListener(s => window.Run(() => changed(s)));
            if (submit != null) field.onEndEdit.AddListener(s =>
            {
                if (!field.wasCanceled && (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)))
                    window.Run(() => submit(s));
            });
            return field;
        }

        internal RectTransform Scroll(RectTransform parent, float x, float y, float w, float h, float contentHeight)
        {
            var viewport = Box(parent, "Viewport", x, y, w, h);
            Paint(viewport, null).color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Box(viewport, "Content", 0, 0, w - 16, Mathf.Max(h, contentHeight));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            var track = Box(viewport, "Track", w - 13, 0, 13, h);
            Paint(track, Theme.Well);
            var handle = Box(track, "Grip", 0, 0, 0, 0);
            handle.pivot = Vector2.one * .5f;
            var thumb = Paint(handle, Theme.Wood);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = thumb;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.value = 1;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        internal void Tip(Component target, string tip)
        {
            if (!target || !window.Options.Tips.Value) return;
            if (target is Graphic graphic) graphic.raycastTarget = true;
            var hint = target.gameObject.AddComponent<Hint>();
            hint.Enter = () => window.ShowTip(tip);
            hint.Exit = () => window.ShowTip(null);
        }
    }

    internal sealed class Hint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Action Enter, Exit;
        public void OnPointerEnter(PointerEventData e) => Enter();
        public void OnPointerExit(PointerEventData e) => Exit();
    }
}