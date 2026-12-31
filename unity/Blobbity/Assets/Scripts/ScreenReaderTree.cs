namespace Blobbity.Player
{

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UI;

// While a screen reader is on, gives it a flat list of what is on screen under Root, in drawing order: each button, labelled element and line of text,
// with its words, role and frame. The list is made again when the words change, and the frames follow the elements as they move.
internal sealed class ScreenReaderTree : MonoBehaviour
{
    private const float RefreshSeconds = 0.2f;

    private readonly List<Entry> _fresh = new List<Entry>();
    private readonly List<Entry> _entries = new List<Entry>();
    private readonly List<AccessibilityNode> _nodes = new List<AccessibilityNode>();
    private readonly List<Text> _texts = new List<Text>();
    private readonly Vector3[] _corners = new Vector3[4];
    private float _nextRefresh;

    public RectTransform Root { get; set; }

    // The hierarchy last given to the screen reader; null while none is on.
    internal AccessibilityHierarchy Hierarchy { get; private set; }

    // ponytail: crawls the whole screen every 0.2 s while a screen reader is on; mark the screens dirty instead if that ever shows in a profile.
    private void Update()
    {
        if (Time.unscaledTime >= _nextRefresh)
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            Refresh();
        }
    }

    internal void Refresh()
    {
        if (!AssistiveSupport.isScreenReaderEnabled || Root == null)
        {
            Hierarchy = null;
            return;
        }

        _fresh.Clear();
        Crawl(Root);
        var rebuild = Hierarchy == null || !SameAsLast();
        if (rebuild)
        {
            _entries.Clear();
            _entries.AddRange(_fresh);
            _nodes.Clear();
            var hierarchy = new AccessibilityHierarchy();
            foreach (var entry in _entries)
            {
                var node = hierarchy.AddNode(entry.Label);
                node.role = entry.Role;
                node.state = entry.State;
                _nodes.Add(node);
            }

            Hierarchy = hierarchy;
        }

        var moved = PlaceFrames();
        if (rebuild)
        {
            AssistiveSupport.activeHierarchy = Hierarchy;
        }
        else if (moved)
        {
            AssistiveSupport.notificationDispatcher.SendLayoutChanged(null);
        }
    }

    private bool SameAsLast()
    {
        if (_fresh.Count != _entries.Count)
        {
            return false;
        }

        for (var i = 0; i < _fresh.Count; i++)
        {
            if (!_fresh[i].Same(_entries[i]))
            {
                return false;
            }
        }

        return true;
    }

    // Everything a screen reader could reach under parent: a modal screen hides what was collected before it.
    private void Crawl(Transform parent)
    {
        for (var i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (!child.gameObject.activeSelf || child is not RectTransform rect)
            {
                continue;
            }

            if (child.GetComponent<ScreenReaderModal>() != null)
            {
                _fresh.Clear();
            }

            var label = child.GetComponent<ScreenReaderLabel>();
            var button = child.GetComponent<Button>();
            var text = child.GetComponent<Text>();
            if (label != null || button != null)
            {
                var words = label != null && label.Text != null ? label.Text : CaptionOf(rect);
                var state = (label != null && label.Selected ? AccessibilityState.Selected : AccessibilityState.None)
                    | (button != null && !button.interactable ? AccessibilityState.Disabled : AccessibilityState.None);
                Add(rect, words, button != null ? AccessibilityRole.Button : AccessibilityRole.Image, state);
            }
            else if (text != null)
            {
                Add(rect, text.text, AccessibilityRole.StaticText, AccessibilityState.None);
            }
            else
            {
                Crawl(child);
            }
        }
    }

    private void Add(RectTransform rect, string words, AccessibilityRole role, AccessibilityState state)
    {
        if (!string.IsNullOrEmpty(words))
        {
            _fresh.Add(new Entry(rect, words, role, state));
        }
    }

    // The words showing on a button.
    private string CaptionOf(RectTransform rect)
    {
        rect.GetComponentsInChildren(false, _texts);
        return string.Join(" ", _texts.ConvertAll(text => text.text).FindAll(words => words.Length > 0));
    }

    // Puts each node's frame where its element is on screen, and hides the ones that are off it. True when any changed.
    private bool PlaceFrames()
    {
        var canvas = Root.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);
        var changed = false;
        for (var i = 0; i < _entries.Count; i++)
        {
            var frame = FrameOf(_entries[i].Rect, camera);
            var visible = frame.Overlaps(screen);
            if (_nodes[i].frame != frame || _nodes[i].isActive != visible)
            {
                _nodes[i].frame = frame;
                _nodes[i].isActive = visible;
                changed = true;
            }
        }

        return changed;
    }

    // The element's box in screen pixels, measured from the top left as the screen reader wants.
    private Rect FrameOf(RectTransform rect, Camera camera)
    {
        rect.GetWorldCorners(_corners);
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var corner in _corners)
        {
            var point = RectTransformUtility.WorldToScreenPoint(camera, corner);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        return new Rect(min.x, Screen.height - max.y, max.x - min.x, max.y - min.y);
    }

    private sealed class Entry
    {
        public Entry(RectTransform rect, string label, AccessibilityRole role, AccessibilityState state)
        {
            Rect = rect;
            Label = label;
            Role = role;
            State = state;
        }

        public RectTransform Rect { get; }

        public string Label { get; }

        public AccessibilityRole Role { get; }

        public AccessibilityState State { get; }

        public bool Same(Entry other) => Rect == other.Rect && Label == other.Label && Role == other.Role && State == other.State;
    }
}
}
