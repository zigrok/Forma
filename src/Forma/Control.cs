// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT
// Control geometry, layout-direction, sizing, and input semantics are adapted from
// Godot Engine's scene/gui/control.cpp, control.h, and container.cpp;
// see THIRD-PARTY-NOTICES.md.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma
{
    /// <summary>Godot-compatible layout direction, including application and system locale resolution through <see cref="UIContext"/>.</summary>
    public enum LayoutDirection { Inherited, ApplicationLocale, LeftToRight, RightToLeft, SystemLocale }

    /// <summary>Godot-compatible text shaping direction. Actual Unicode shaping is provided by the active text renderer.</summary>
    public enum TextDirection { Auto, LeftToRight, RightToLeft, Inherited }

    /// <summary>Matches Godot's Control.GrowDirection: how a control's position compensates when an anchor-resolved size is clamped up to its minimum size.</summary>
    public enum GrowDirection { Begin, End, Both }

    /// <summary>
    /// Retained-mode UI element modelled after Godot's Control. Coordinates are relative to the parent;
    /// anchors and offsets are resolved during layout.
    /// </summary>
    public class Control : IAddChild<Control>, INotifyPropertyChanged
    {
        private readonly List<Control> _children = new List<Control>();
        private readonly List<Control> _visualChildren = new List<Control>();
        private readonly List<Control> _inheritanceChildren = new List<Control>();
        private readonly ReadOnlyCollection<Control> _readOnlyChildren;
        private Vector2 _position;
        private Vector2? _cachedGlobalPosition;
        private bool? _cachedHasWorldTransform;
        private Control _visualParent;
        [ThreadStatic] private static int _projectionRemovalNotifications;
        [ThreadStatic] private static HashSet<Control> _ancestryVisitBuffer;
        private Vector2 _size;
        private Vector2 _customMinimumSize;
        private CssExtent _cssWidth;
        private CssExtent _cssHeight;
        private CssExtent _cssMinWidth;
        private CssExtent _cssMinHeight;
        private CssExtent _cssMaxWidth;
        private CssExtent _cssMaxHeight;
        private CssExtent? _cssInlineMaxWidth;
        private CssExtent? _cssInlineMaxHeight;
        private Vector2 _customMaximumSize = new Vector2(-1, -1);
        private float _width = float.NaN;
        private float _height = float.NaN;
        private float _minWidth;
        private float _minHeight;
        private float _maxWidth = float.PositiveInfinity;
        private float _maxHeight = float.PositiveInfinity;
        private float _aspectRatio = float.NaN;
        private float _opacity = 1;
        private Color? _foreground;
        private UIFontFamily _fontFamily;
        private float? _fontSize;
        private UIFontWeight? _fontWeight;
        private int _cssFontWeight;
        private float? _fontVariationWeight;
        private UIFontStyle? _fontStyle;
        private UIFontStretch? _fontStretch;
        private string _language;
        private LayoutDirection _layoutDirection;
        private bool _layoutDirty = true;
        private int _zIndex;
        private long _treeOrder;
        private long _nextChildOrder;
        private bool _childOrderDirty = true;
        private List<Control> _childrenInDrawOrder;
        private readonly ObservableStyleDictionary _styleOverrides;
        private readonly Dictionary<string, ThemeIcon?> _iconOverrides = new Dictionary<string, ThemeIcon?>(StringComparer.Ordinal);
        private Theme _themeOverride;
        private object _dataContext;
        private bool _hasLocalDataContext;
        private bool _enabled = true;
        private bool _isHovered;
        private bool _isFocused;
        private readonly HashSet<string> _pseudoStates = new HashSet<string>(StringComparer.Ordinal);
        private string _name;
        private Visibility _visibility = Visibility.Visible;
        private string _shaderEffect = string.Empty;
        private ShaderClock _shaderClock;
        /// <summary>Optional registered overlay name. Set with -f-ShaderEffect or a style setter.</summary>
        public string ShaderEffect
        {
            get => _shaderEffect;
            set => SetValue(ref _shaderEffect, value ?? string.Empty, nameof(ShaderEffect));
        }
        private string _tooltipText = string.Empty;
        private MouseFilter _mouseFilter;
        private FocusMode _focusMode;
        private Control _focusNext;
        private Control _focusPrevious;
        private Control _focusNeighborLeft;
        private Control _focusNeighborTop;
        private Control _focusNeighborRight;
        private Control _focusNeighborBottom;
        private bool _clipContents;
        private bool _clipToBounds;
        private Geometry _clip;
        private Brush _opacityMask;
        private VisualEffect _effect;
        private Transform _renderTransform;
        private Vector2 _transformOrigin = new Vector2(.5f);
        private bool _isHitTestVisible = true;
        private PixelSnapping _pixelSnapping = PixelSnapping.Inherited;
        private Cursor _cursor = Cursor.Inherited;
        private object _toolTip;
        private SizeFlags _horizontalSizeFlags;
        private SizeFlags _verticalSizeFlags;
        private HorizontalAlignment _horizontalAlignment = HorizontalAlignment.Fill;
        private VerticalAlignment _verticalAlignment = VerticalAlignment.Fill;
        private float _sizeFlagsStretchRatio = 1f;
        private Thickness _margins;
        private GrowDirection _hGrowDirection = GrowDirection.End;
        private GrowDirection _vGrowDirection = GrowDirection.End;
        private AccessibilityPeer _accessibilityPeer;
        private static int _nextAccessibilityId;
        private string _automationId = string.Empty;
        private string _accessibilityLabel;

        public Control()
        {
            _readOnlyChildren = _children.AsReadOnly();
            _styleOverrides = new ObservableStyleDictionary(ThemeStyleOverridesChanged);
            MouseFilter = MouseFilter.Stop;
            FocusMode = FocusMode.None;
            Visible = true;
            HorizontalSizeFlags = SizeFlags.Fill;
            VerticalSizeFlags = SizeFlags.Fill;
            Classes.Changed += ClassesChanged;
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                NameChanged?.Invoke(this, EventArgs.Empty);
                OnPropertyChanged(nameof(Name));
            }
        }
            public Control Parent { get; private set; }
        public Control VisualParent
        {
            get => _visualParent;
            private set
            {
                _visualParent = value;
                InvalidateGlobalPosition();
                InvalidateWorldTransformPresence();
            }
        }
        internal Control InheritanceParent { get; private set; }
        internal bool IsXamlInfrastructure { get; set; }
        public ReadOnlyCollection<Control> Children => _readOnlyChildren;
        public UIContext Context { get; private set; }
        public ResourceDictionary Resources { get; } = new ResourceDictionary();
        internal Dictionary<object, IXamlValueEntry> XamlValueEntries { get; set; }
        public ControlClassList Classes { get; } = new ControlClassList();
        public IDictionary<string, StyleBox> ThemeStyleOverrides => _styleOverrides;
        public bool HasLocalDataContext => _hasLocalDataContext;
        public object DataContext
        {
            get => _hasLocalDataContext ? _dataContext : InheritanceParent?.DataContext;
            set
            {
                var previous = DataContext;
                var hadLocalValue = _hasLocalDataContext;
                _dataContext = value;
                _hasLocalDataContext = true;
                if (!hadLocalValue) OnPropertyChanged(nameof(HasLocalDataContext));
                NotifyDataContextChanged(previous, DataContext);
            }
        }
        /// <summary>Optional theme applied to this control and inherited by its descendants while drawing.</summary>
        public Theme ThemeOverride
        {
            get => _themeOverride;
            set
            {
                if (ReferenceEquals(_themeOverride, value)) return;
                if (_themeOverride != null) _themeOverride.Changed -= ThemeOverrideChanged;
                _themeOverride = value;
                if (_themeOverride != null) _themeOverride.Changed += ThemeOverrideChanged;
                MarkThemeDirty();
                QueueLayout();
                OnPropertyChanged(nameof(ThemeOverride));
            }
        }
        /// <summary>Text presented by <see cref="UIContext"/> after the pointer rests over this control.</summary>
        public string TooltipText { get => _tooltipText; set => SetValue(ref _tooltipText, value ?? string.Empty, nameof(TooltipText)); }
        private bool _visible;
        /// <summary>Matches Godot's Control.visible: toggling it requeues the parent's layout, since Container wires each child's visibility_changed signal to queue_sort().</summary>
        public bool Visible
        {
            get => _visible;
            set
            {
                var visibility = value ? Visibility.Visible : Visibility.Collapsed;
                if (_visible == value && _visibility == visibility) return;
                var visibleChanged = _visible != value;
                var visibilityChanged = _visibility != visibility;
                _visible = value;
                _visibility = visibility;
                if (!value) Context?.ResetInteractionState(this);
                QueueLayout();
                if (visibleChanged) OnPropertyChanged(nameof(Visible));
                if (visibilityChanged) OnPropertyChanged(nameof(Visibility));
            }
        }
        public Visibility Visibility
        {
            get => _visibility;
            set
            {
                if (!Enum.IsDefined(typeof(Visibility), value)) throw new ArgumentOutOfRangeException(nameof(value));
                if (_visibility == value) return;
                var visible = value != Visibility.Collapsed;
                var visibleChanged = _visible != visible;
                _visibility = value;
                _visible = visible;
                if (value != Visibility.Visible) Context?.ResetInteractionState(this);
                QueueLayout();
                OnPropertyChanged(nameof(Visibility));
                if (visibleChanged) OnPropertyChanged(nameof(Visible));
            }
        }
        internal bool IsRendered => _visibility == Visibility.Visible;
        internal bool ParticipatesInLayout => _visibility != Visibility.Collapsed;
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                var previous = CaptureInheritedStates();
                _enabled = value;
                if (!value) Context?.ResetInteractionState(this);
                EnabledChanged?.Invoke(this, EventArgs.Empty);
                OnPropertyChanged(nameof(Enabled));
                NotifyInheritedStateChanges(previous);
            }
        }
        public bool IsEffectivelyEnabled => Enabled && (InheritanceParent?.IsEffectivelyEnabled ?? true);
        public virtual bool IsPseudoStateActive(string state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var own = state switch
            {
                "hover" => _isHovered,
                "focus" => _isFocused,
                "focus-within" => HasFocusedVisualDescendant(),
                "disabled" => !IsEffectivelyEnabled,
                _ => _pseudoStates.Contains(state),
            };
            return own || (_pseudoStateSource != null && state != "disabled" && _pseudoStateSource.IsPseudoStateActive(state));
        }

        private Dictionary<string, string> _data;

        /// <summary>Raised when a data attribute (the equivalent of an HTML data-* attribute) is set, changed or removed.</summary>
        public event EventHandler DataChanged;

        /// <summary>The value of a data attribute, or null when it is not set. Style selectors such as <c>[data-state="open"]</c> read these.</summary>
        public string GetData(string name) => _data != null && _data.TryGetValue(name, out var value) ? value : null;

        /// <summary>Sets a data attribute; a null value removes it. Styles that select on it re-evaluate.</summary>
        public void SetData(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A data attribute name is required.", nameof(name));
            if (value == null) { if (_data == null || !_data.Remove(name)) return; }
            else
            {
                _data ??= new Dictionary<string, string>(StringComparer.Ordinal);
                if (_data.TryGetValue(name, out var existing) && existing == value) return;
                _data[name] = value;
            }
            DataChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Data attributes as <c>name=value;name2=value2</c>, for markup. Setting replaces every attribute.</summary>
        public string DataSet
        {
            get => _data == null ? string.Empty : string.Join(";", _data.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value));
            set
            {
                foreach (var name in (_data?.Keys.ToArray() ?? Array.Empty<string>())) SetData(name, null);
                foreach (var part in (value ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var eq = part.IndexOf('=');
                    if (eq > 0) SetData(part.Substring(0, eq).Trim(), part.Substring(eq + 1).Trim());
                }
            }
        }

        private Control _pseudoStateSource;
        private EventHandler<ControlPseudoStateChangedEventArgs> _pseudoStateSourceHandler;

        /// <summary>
        /// A control whose pseudo-states this control also reports, so content shown inside a container (a list row's view in its
        /// item container) can match the container's <c>:hover</c>, <c>:selected</c> and <c>:current</c> state in style rules.
        /// Change notifications are forwarded, so styles re-evaluate when the source changes.
        /// </summary>
        public Control PseudoStateSource
        {
            get => _pseudoStateSource;
            set
            {
                if (ReferenceEquals(_pseudoStateSource, value)) return;
                if (_pseudoStateSource != null && _pseudoStateSourceHandler != null) _pseudoStateSource.PseudoStateChanged -= _pseudoStateSourceHandler;
                _pseudoStateSource = value;
                _pseudoStateSourceHandler = null;
                if (value != null)
                {
                    _pseudoStateSourceHandler = (_, args) => PseudoStateChanged?.Invoke(this, args);
                    value.PseudoStateChanged += _pseudoStateSourceHandler;
                }
                PseudoStateChanged?.Invoke(this, new ControlPseudoStateChangedEventArgs("hover") { AllStatesChanged = true });
            }
        }
        public MouseFilter MouseFilter { get => _mouseFilter; set => SetValue(ref _mouseFilter, value, nameof(MouseFilter)); }
        public FocusMode FocusMode { get => _focusMode; set => SetValue(ref _focusMode, value, nameof(FocusMode)); }
        /// <summary>Whether focus may currently land here; content-dependent stops can decline while they have nothing to focus.</summary>
        public bool AcceptsFocus => FocusMode != FocusMode.None && CanTakeFocus;
        internal virtual bool CanTakeFocus => true;
        /// <summary>
        /// Whether a pointer press on this control is the control's own interaction, so a list row it sits in must not also
        /// treat the press as row content and select or activate the row. Widgets answer true even when they are not
        /// focusable (<c>tabindex="-1"</c>): staying out of the Tab order does not make a button decorative.
        /// </summary>
        internal virtual bool ConsumesPointerPress => FocusMode != FocusMode.None;
        /// <summary>Moves between stops inside this control on Tab; returns false when focus should leave it.</summary>
        internal virtual bool MoveFocusWithin(bool backwards) => false;
        internal virtual void EnterFocus(bool backwards) { }
        /// <summary>Optional explicit focus order used before tree traversal.</summary>
        public Control FocusNext { get => _focusNext; set => SetValue(ref _focusNext, value, nameof(FocusNext)); }
        /// <summary>Optional reverse focus order used before tree traversal.</summary>
        public Control FocusPrevious { get => _focusPrevious; set => SetValue(ref _focusPrevious, value, nameof(FocusPrevious)); }
        /// <summary>Optional directional focus neighbor.</summary>
        public Control FocusNeighborLeft { get => _focusNeighborLeft; set => SetValue(ref _focusNeighborLeft, value, nameof(FocusNeighborLeft)); }
        /// <summary>Optional directional focus neighbor.</summary>
        public Control FocusNeighborTop { get => _focusNeighborTop; set => SetValue(ref _focusNeighborTop, value, nameof(FocusNeighborTop)); }
        /// <summary>Optional directional focus neighbor.</summary>
        public Control FocusNeighborRight { get => _focusNeighborRight; set => SetValue(ref _focusNeighborRight, value, nameof(FocusNeighborRight)); }
        /// <summary>Optional directional focus neighbor.</summary>
        public Control FocusNeighborBottom { get => _focusNeighborBottom; set => SetValue(ref _focusNeighborBottom, value, nameof(FocusNeighborBottom)); }
        public bool ClipContents { get => _clipContents; set => SetValue(ref _clipContents, value, nameof(ClipContents)); }
        /// <summary>Brush for an outline that does not participate in layout or input.</summary>
        public Brush OutlineBrush { get; set; }
        /// <summary>The outline stroke width in logical pixels. Zero hides the outline.</summary>
        public float OutlineWidth { get; set; }
        /// <summary>The logical-pixel offset of the outline from the control boundary.</summary>
        public float OutlineOffset { get; set; }
        private FractionalBorderPaint _outlinePaint;
        internal virtual CornerRadius OutlineRadius => default;
        public bool ClipToBounds { get => _clipToBounds; set => SetValue(ref _clipToBounds, value, nameof(ClipToBounds)); }
        public Geometry Clip { get => _clip; set => SetValue(ref _clip, value, nameof(Clip)); }
        public Brush OpacityMask { get => _opacityMask; set => SetValue(ref _opacityMask, value, nameof(OpacityMask)); }
        public VisualEffect Effect { get => _effect; set => SetValue(ref _effect, value, nameof(Effect)); }
        public Transform RenderTransform { get => _renderTransform; set => SetGeometryValue(ref _renderTransform, value, nameof(RenderTransform)); }
        public Vector2 TransformOrigin { get => _transformOrigin; set => SetGeometryValue(ref _transformOrigin, value, nameof(TransformOrigin)); }
        public float Opacity
        {
            get => _opacity;
            set
            {
                if (!float.IsFinite(value) || value < 0 || value > 1) throw new ArgumentOutOfRangeException(nameof(value));
                if (_opacity == value) return;
                _opacity = value;
                OnPropertyChanged(nameof(Opacity));
            }
        }
        public bool IsHitTestVisible { get => _isHitTestVisible; set => SetValue(ref _isHitTestVisible, value, nameof(IsHitTestVisible)); }
        public PixelSnapping PixelSnapping
        {
            get => _pixelSnapping;
            set
            {
                if (_pixelSnapping == value) return;
                var previous = CaptureInheritedValues(control => control.IsPixelSnappingEnabled);
                _pixelSnapping = value;
                OnPropertyChanged(nameof(PixelSnapping));
                NotifyInheritedValueChanges(previous, control => control.IsPixelSnappingEnabled, nameof(IsPixelSnappingEnabled));
            }
        }
        public bool IsPixelSnappingEnabled => PixelSnapping switch { PixelSnapping.Enabled => true, PixelSnapping.Disabled => false, _ => InheritanceParent?.IsPixelSnappingEnabled ?? true };
        public Cursor Cursor
        {
            get => _cursor;
            set
            {
                if (_cursor == value) return;
                var previous = CaptureInheritedValues(control => control.EffectiveCursor);
                _cursor = value;
                OnPropertyChanged(nameof(Cursor));
                NotifyInheritedValueChanges(previous, control => control.EffectiveCursor, nameof(EffectiveCursor));
            }
        }
        public Cursor EffectiveCursor => Cursor == Cursor.Inherited ? InheritanceParent?.EffectiveCursor ?? Cursor.Arrow : Cursor;
        /// <summary>
        /// Cursor for one pointer position, in the same global coordinates pointer events receive.
        /// Controls with a sub-region that behaves differently from the rest of their surface - a
        /// split container's dragger, a resize grip - override this so the pointer advertises that
        /// region before it is pressed; everything else applies <see cref="EffectiveCursor"/> across
        /// its whole extent. Mirrors Godot's <c>Control._get_cursor_shape</c>.
        /// </summary>
        public virtual Cursor GetCursorAt(Point position) => EffectiveCursor;
        public object ToolTip { get => _toolTip; set => SetValue(ref _toolTip, value, nameof(ToolTip)); }
        public Color? Foreground
        {
            get => _foreground ?? InheritanceParent?.Foreground;
            set
            {
                if (_foreground == value) return;
                var previous = CaptureInheritedValues(control => control.Foreground);
                _foreground = value;
                NotifyInheritedValueChanges(previous, control => control.Foreground, nameof(Foreground));
            }
        }

        internal Color? ResolveLabelForeground()
        {
            // Explicit CSS paint on a button also applies to its template labels when disabled.
            // A caption's authored color, or a color nearer than the button, still takes precedence.
            Color? foreground = null;
            for (var control = this; control != null; control = control.InheritanceParent)
            {
                if (control is BaseButton { CssTextColor: { } buttonColor }) return foreground ?? buttonColor;
                foreground ??= control._foreground;
                if (Enabled && foreground.HasValue) return foreground;
            }
            return null;
        }

        public UIFontFamily FontFamily { get => _fontFamily ?? InheritanceParent?.FontFamily; set { if (ReferenceEquals(_fontFamily, value)) return; var previous = CaptureInheritedValues(control => control.FontFamily); _fontFamily = value; QueueLayout(); NotifyInheritedValueChanges(previous, control => control.FontFamily, nameof(FontFamily)); } }
        public float FontSize
        {
            get => _fontSize ?? InheritanceParent?.FontSize ?? 0;
            set
            {
                if (!float.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                if (_fontSize == value) return;
                var previous = CaptureInheritedValues(control => control.FontSize);
                _fontSize = value;
                QueueLayout();
                NotifyInheritedValueChanges(previous, control => control.FontSize, nameof(FontSize));
            }
        }
        public UIFontWeight FontWeight
        {
            get => _fontWeight ?? (_cssFontWeight == 0 ? InheritanceParent?.FontWeight ?? UIFontWeight.Normal
                : (UIFontWeight)((_cssFontWeight + 50) / 100 * 100));
            set
            {
                if (!Enum.IsDefined(typeof(UIFontWeight), value)) throw new ArgumentOutOfRangeException(nameof(value));
                if (_fontWeight == value) return;
                var previous = CaptureInheritedValues(control => control.FontWeightState);
                _fontWeight = value;
                NotifyFontWeightChanges(previous);
            }
        }

        /// <summary>Standard CSS font weight in 25-unit steps from 100 to 900. Zero clears the local declaration.</summary>
        public int CssFontWeight
        {
            get => _cssFontWeight;
            set
            {
                if (value != 0 && (value < 100 || value > 900 || value % 25 != 0))
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (_cssFontWeight == value) return;
                var previous = CaptureInheritedValues(control => control.FontWeightState);
                _cssFontWeight = value;
                OnPropertyChanged(nameof(CssFontWeight));
                NotifyFontWeightChanges(previous);
            }
        }

        private int EffectiveCssFontWeight => _fontWeight.HasValue ? 0
            : _cssFontWeight != 0 ? _cssFontWeight : InheritanceParent?.EffectiveCssFontWeight ?? 0;
        private (UIFontWeight Face, int Css) FontWeightState => (FontWeight, EffectiveCssFontWeight);

        private static void NotifyFontWeightChanges(Dictionary<Control, (UIFontWeight Face, int Css)> previous)
        {
            foreach (var pair in previous)
            {
                if (pair.Value == pair.Key.FontWeightState) continue;
                pair.Key.QueueLayout();
                pair.Key.OnPropertyChanged(nameof(FontWeight));
            }
        }
        /// <summary>Variation-axis weight (wght) applied to dynamic fonts that have one; NaN means inherit from the parent, and a value overrides the font's own weight.</summary>
        public float FontVariationWeight
        {
            get => _fontVariationWeight ?? InheritanceParent?.FontVariationWeight ?? float.NaN;
            set
            {
                if (!float.IsNaN(value) && (!float.IsFinite(value) || value < 1 || value > 1000)) throw new ArgumentOutOfRangeException(nameof(value));
                if (float.IsNaN(value))
                {
                    if (!_fontVariationWeight.HasValue) return;
                    var inheritedPrevious = CaptureInheritedValues(control => control.FontVariationWeight);
                    _fontVariationWeight = null;
                    QueueLayout();
                    NotifyInheritedValueChanges(inheritedPrevious, control => control.FontVariationWeight, nameof(FontVariationWeight));
                    return;
                }
                if (_fontVariationWeight == value) return;
                var previous = CaptureInheritedValues(control => control.FontVariationWeight);
                _fontVariationWeight = value;
                QueueLayout();
                NotifyInheritedValueChanges(previous, control => control.FontVariationWeight, nameof(FontVariationWeight));
            }
        }
        public UIFontStyle FontStyle { get => _fontStyle ?? InheritanceParent?.FontStyle ?? UIFontStyle.Normal; set { if (!Enum.IsDefined(typeof(UIFontStyle), value)) throw new ArgumentOutOfRangeException(nameof(value)); if (_fontStyle == value) return; var previous = CaptureInheritedValues(control => control.FontStyle); _fontStyle = value; QueueLayout(); NotifyInheritedValueChanges(previous, control => control.FontStyle, nameof(FontStyle)); } }
        public UIFontStretch FontStretch { get => _fontStretch ?? InheritanceParent?.FontStretch ?? UIFontStretch.Normal; set { if (!Enum.IsDefined(typeof(UIFontStretch), value)) throw new ArgumentOutOfRangeException(nameof(value)); if (_fontStretch == value) return; var previous = CaptureInheritedValues(control => control.FontStretch); _fontStretch = value; QueueLayout(); NotifyInheritedValueChanges(previous, control => control.FontStretch, nameof(FontStretch)); } }
        public string Language { get => _language ?? InheritanceParent?.Language ?? string.Empty; set { value ??= string.Empty; if (_language == value) return; var previous = CaptureInheritedValues(control => control.Language); _language = value; QueueLayout(); NotifyInheritedValueChanges(previous, control => control.Language, nameof(Language)); } }
        /// <summary>Controls bidirectional layout inheritance for containers and alignment-aware controls.</summary>
        public LayoutDirection LayoutDirection
        {
            get => _layoutDirection;
            set
            {
                if (_layoutDirection == value) return;
                var previous = CaptureInheritedStates();
                _layoutDirection = value;
                QueueLayout();
                OnPropertyChanged(nameof(LayoutDirection));
                NotifyInheritedStateChanges(previous);
            }
        }
        /// <summary>Whether this control resolves to right-to-left layout.</summary>
        public bool IsLayoutRtl()
        {
            if (LayoutDirection == Forma.LayoutDirection.RightToLeft) return true;
            if (LayoutDirection == Forma.LayoutDirection.LeftToRight) return false;
            if (LayoutDirection == Forma.LayoutDirection.ApplicationLocale || LayoutDirection == Forma.LayoutDirection.SystemLocale)
                return Context?.ResolveLayoutDirection(LayoutDirection) ?? System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;
            return InheritanceParent?.IsLayoutRtl() ?? (Context?.ResolveLayoutDirection(Forma.LayoutDirection.Inherited) ?? System.Globalization.CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft);
        }
        public LayoutDirection EffectiveLayoutDirection => IsLayoutRtl() ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;
        /// <summary>
        /// Drawing and pointer-picking order. Higher values are painted above and receive input before
        /// lower values; equal values retain tree insertion order.
        /// </summary>
        public int ZIndex
        {
            get => _zIndex;
            set
            {
                if (_zIndex == value) return;
                _zIndex = value;
                if (VisualParent != null) VisualParent._childOrderDirty = true;
                else Context?.MarkRootOrderDirty();
                OnPropertyChanged(nameof(ZIndex));
            }
        }
        public SizeFlags HorizontalSizeFlags { get => _horizontalSizeFlags; set => SetValue(ref _horizontalSizeFlags, value, nameof(HorizontalSizeFlags), true); }
        public SizeFlags VerticalSizeFlags { get => _verticalSizeFlags; set => SetValue(ref _verticalSizeFlags, value, nameof(VerticalSizeFlags), true); }
        public HorizontalAlignment HorizontalAlignment { get => _horizontalAlignment; set => SetValue(ref _horizontalAlignment, value, nameof(HorizontalAlignment), true); }
        public VerticalAlignment VerticalAlignment { get => _verticalAlignment; set => SetValue(ref _verticalAlignment, value, nameof(VerticalAlignment), true); }
        public float SizeFlagsStretchRatio { get => _sizeFlagsStretchRatio; set => SetValue(ref _sizeFlagsStretchRatio, value, nameof(SizeFlagsStretchRatio), true); }
        public Thickness Margins
        {
            get => _margins;
            set
            {
                if (!SetValue(ref _margins, value, nameof(Margins), true)) return;
                OnPropertyChanged(nameof(Margin));
            }
        }
        public Thickness Margin { get => Margins; set => Margins = value; }
        public float Width { get => _width; set => SetValue(ref _width, ValidateDimension(value, nameof(value), true), nameof(Width), true); }
        public float Height { get => _height; set => SetValue(ref _height, ValidateDimension(value, nameof(value), true), nameof(Height), true); }
        public float MinWidth { get => _minWidth; set => SetValue(ref _minWidth, ValidateDimension(value, nameof(value), false), nameof(MinWidth), true); }
        public float MinHeight { get => _minHeight; set => SetValue(ref _minHeight, ValidateDimension(value, nameof(value), false), nameof(MinHeight), true); }
        public float MaxWidth { get => _maxWidth; set => SetValue(ref _maxWidth, ValidateMaximum(value, nameof(value)), nameof(MaxWidth), true); }
        public float MaxHeight { get => _maxHeight; set => SetValue(ref _maxHeight, ValidateMaximum(value, nameof(value)), nameof(MaxHeight), true); }
        public float AspectRatio
        {
            get => _aspectRatio;
            set
            {
                if (!float.IsNaN(value) && (!float.IsFinite(value) || value <= 0)) throw new ArgumentOutOfRangeException(nameof(value));
                SetValue(ref _aspectRatio, value, nameof(AspectRatio), true);
            }
        }
        public Vector2 CustomMinimumSize
        {
            get => new Vector2(ResolveCssMinimum(_cssWidth, _cssMinWidth, _customMinimumSize.X, ResolveCssMaximum(EffectiveCssMaximumWidth, _cssMinWidth, _customMaximumSize.X)),
                ResolveCssMinimum(_cssHeight, _cssMinHeight, _customMinimumSize.Y, ResolveCssMaximum(EffectiveCssMaximumHeight, _cssMinHeight, _customMaximumSize.Y)));
            set => SetValue(ref _customMinimumSize, Vector2.Max(Vector2.Zero, value), nameof(CustomMinimumSize), true);
        }
        public Vector2 CustomMaximumSize
        {
            get
            {
                var width = ResolveCssMaximum(EffectiveCssMaximumWidth, _cssMinWidth, _customMaximumSize.X);
                var height = ResolveCssMaximum(EffectiveCssMaximumHeight, _cssMinHeight, _customMaximumSize.Y);
                return new Vector2(_cssWidth.IsAuto ? width : ResolveCssMinimum(_cssWidth, _cssMinWidth, _customMinimumSize.X, width),
                    _cssHeight.IsAuto ? height : ResolveCssMinimum(_cssHeight, _cssMinHeight, _customMinimumSize.Y, height));
            }
            set
            {
                if (!float.IsFinite(value.X) || !float.IsFinite(value.Y)) return;
                SetValue(ref _customMaximumSize, new Vector2(value.X < 0 ? -1 : value.X, value.Y < 0 ? -1 : value.Y), nameof(CustomMaximumSize), true);
            }
        }
        /// <summary>The preferred width used by CSS layout.</summary>
        public CssExtent CssWidth { get => _cssWidth; set => SetCssExtent(ref _cssWidth, value, nameof(CssWidth)); }
        /// <summary>The preferred height used by CSS layout.</summary>
        public CssExtent CssHeight { get => _cssHeight; set => SetCssExtent(ref _cssHeight, value, nameof(CssHeight)); }
        /// <summary>The minimum width used by CSS layout.</summary>
        public CssExtent CssMinWidth { get => _cssMinWidth; set => SetCssExtent(ref _cssMinWidth, value, nameof(CssMinWidth)); }
        /// <summary>The minimum height used by CSS layout.</summary>
        public CssExtent CssMinHeight { get => _cssMinHeight; set => SetCssExtent(ref _cssMinHeight, value, nameof(CssMinHeight)); }

        /// <summary>The maximum width used by CSS layout.</summary>
        public CssExtent CssMaxWidth { get => _cssMaxWidth; set => SetCssExtent(ref _cssMaxWidth, value, nameof(CssMaxWidth)); }
        /// <summary>The maximum height used by CSS layout.</summary>
        public CssExtent CssMaxHeight { get => _cssMaxHeight; set => SetCssExtent(ref _cssMaxHeight, value, nameof(CssMaxHeight)); }

        // Keep inline maximums above selector and adaptive declarations, including an explicit "none".
        /// <summary>The inline maximum width, which takes precedence over a stylesheet maximum.</summary>
        public CssExtent CssInlineMaxWidth { get => _cssInlineMaxWidth.GetValueOrDefault(); set => SetInlineCssExtent(ref _cssInlineMaxWidth, value, nameof(CssInlineMaxWidth)); }
        /// <summary>The inline maximum height, which takes precedence over a stylesheet maximum.</summary>
        public CssExtent CssInlineMaxHeight { get => _cssInlineMaxHeight.GetValueOrDefault(); set => SetInlineCssExtent(ref _cssInlineMaxHeight, value, nameof(CssInlineMaxHeight)); }

        private CssExtent EffectiveCssMaximumWidth => _cssInlineMaxWidth ?? _cssMaxWidth;
        private CssExtent EffectiveCssMaximumHeight => _cssInlineMaxHeight ?? _cssMaxHeight;
        private bool UsesViewportExtent => _cssWidth.IsViewportRelative || _cssHeight.IsViewportRelative ||
            _cssMinWidth.IsViewportRelative || _cssMinHeight.IsViewportRelative ||
            EffectiveCssMaximumWidth.IsViewportRelative || EffectiveCssMaximumHeight.IsViewportRelative;

        private float ResolveCssMaximum(CssExtent cssMaximum, CssExtent cssMinimum, float maximum)
        {
            if (cssMaximum.IsAuto) return maximum;
            var viewport = Context?.ViewportSize ?? Vector2.Zero;
            var cssLimit = cssMaximum.Resolve(viewport);
            // A CSS minimum overrides a conflicting CSS maximum.
            if (!cssMinimum.IsAuto) cssLimit = MathF.Max(cssLimit, cssMinimum.Resolve(viewport));
            return maximum < 0 ? cssLimit : MathF.Min(maximum, cssLimit);
        }

        private float ResolveCssMinimum(CssExtent extent, CssExtent cssMinimum, float minimum, float maximum)
        {
            var viewport = Context?.ViewportSize ?? Vector2.Zero;
            if (!cssMinimum.IsAuto) minimum = cssMinimum.Resolve(viewport);
            if (extent.IsAuto) return minimum;
            var value = extent.Resolve(viewport);
            return MathF.Max(minimum, maximum < 0 ? value : MathF.Min(maximum, value));
        }

        private void SetCssExtent(ref CssExtent field, CssExtent value, string property)
        {
            if (field == value) return;
            var wasRelative = UsesViewportExtent;
            field = value;
            CssExtentChanged(wasRelative, property);
        }

        private void SetInlineCssExtent(ref CssExtent? field, CssExtent value, string property)
        {
            if (field == value) return;
            var wasRelative = UsesViewportExtent;
            field = value;
            CssExtentChanged(wasRelative, property);
        }

        private void CssExtentChanged(bool wasRelative, string property)
        {
            if (Context != null && wasRelative != UsesViewportExtent)
            {
                if (wasRelative) Context.ViewportSizeChanged -= UpdateViewportExtent;
                else Context.ViewportSizeChanged += UpdateViewportExtent;
            }
            QueueLayout();
            OnPropertyChanged(property);
        }

        private void UpdateViewportExtent(object sender, EventArgs args) => QueueLayout();
        public Vector2 Position { get => _position; set => SetGeometryValue(ref _position, value, nameof(Position), true); }
        public Vector2 Size { get => _size; set => SetGeometryValue(ref _size, Vector2.Max(Vector2.Zero, value), nameof(Size), true); }
        public float AnchorLeft { get; private set; }
        public float AnchorTop { get; private set; }
        public float AnchorRight { get; private set; }
        public float AnchorBottom { get; private set; }
        public float OffsetLeft { get; private set; }
        public float OffsetTop { get; private set; }
        public float OffsetRight { get; private set; }
        public float OffsetBottom { get; private set; }
        /// <summary>Matches Godot's Control.GrowHorizontal (default GROW_DIRECTION_END): how the horizontal position compensates when the anchor-resolved width is clamped up to the minimum size.</summary>
        public GrowDirection HGrowDirection { get => _hGrowDirection; set => SetValue(ref _hGrowDirection, value, nameof(HGrowDirection), true); }
        /// <summary>Matches Godot's Control.GrowVertical (default GROW_DIRECTION_END): how the vertical position compensates when the anchor-resolved height is clamped up to the minimum size.</summary>
        public GrowDirection VGrowDirection { get => _vGrowDirection; set => SetValue(ref _vGrowDirection, value, nameof(VGrowDirection), true); }
        public Rectangle Bounds => GetBounds(GlobalPosition);
        public Rectangle VisualBounds => GetVisualBounds(Bounds);
        public Rectangle FocusBounds => VisualBounds;
        public Rectangle AccessibilityBounds => VisualBounds;
        public AccessibilityPeer AccessibilityPeer => _accessibilityPeer ??= CreateAccessibilityPeer();
        /// <summary>
        /// Identity for this control instance, unique within the process and stable for its whole
        /// lifetime. Assigned at construction and never reassigned, so it survives a template reload:
        /// reloading rebuilds a template's visual children, not the templated control itself.
        /// <para>
        /// This is what lets an accessibility tree be diffed rather than re-walked, and what lets an
        /// out-of-process client refer to a node it saw earlier. It is deliberately not an
        /// author-facing identifier - use <see cref="AutomationId"/> for that, since this value is
        /// allocation-ordered and so differs between runs.
        /// </para>
        /// </summary>
        public int AccessibilityId { get; } = AllocateAccessibilityId();
        /// <summary>
        /// Next value from the identity sequence. Peers that are not backed by a control of their
        /// own - a virtualized item's peer, say - draw from the same sequence so every node in an
        /// accessibility tree has a distinct id, which is what lets a snapshot be diffed by id.
        /// </summary>
        internal static int AllocateAccessibilityId() => System.Threading.Interlocked.Increment(ref _nextAccessibilityId);
        /// <summary>
        /// Stable, author-assigned identifier for tests and automation to target, independent of
        /// anything the user sees. <see cref="Name"/> doubles as the accessible name and so changes
        /// when a control is relabelled or localized; an automation id is a contract that does not.
        /// Empty by default, in which case callers fall back to role and name.
        /// </summary>
        public string AutomationId
        {
            get => _automationId;
            set => SetValue(ref _automationId, value, nameof(AutomationId));
        }
        public string AccessibilityLabel
        {
            get => _accessibilityLabel;
            set => SetValue(ref _accessibilityLabel, value, nameof(AccessibilityLabel));
        }
        public virtual AccessibilityRole AccessibilityRole => AccessibilityRole.Generic;
        public virtual string AccessibilityName => string.IsNullOrEmpty(AccessibilityLabel) ? Name ?? string.Empty : AccessibilityLabel;
        public virtual string AccessibilityValue => string.Empty;
        public virtual AccessibilityActions AccessibilityActions => FocusMode == FocusMode.None ? AccessibilityActions.None : AccessibilityActions.Focus;
        public virtual AccessibilityStates AccessibilityStates =>
            (!IsEffectivelyEnabled ? AccessibilityStates.Disabled : AccessibilityStates.None) |
            (IsPseudoStateActive("focus") ? AccessibilityStates.Focused : AccessibilityStates.None);
        public Vector2 GlobalPosition => _projectionRemovalNotifications == 0
            ? _cachedGlobalPosition ??= ResolveGlobalPosition()
            : ResolveGlobalPosition();

        private Vector2 ResolveGlobalPosition() =>
            VisualParent is { } parent ? parent.GlobalPosition + Position : Position;

        // Cache transform presence only. A transform resource can change its matrix in place.
        private bool HasWorldTransform => _projectionRemovalNotifications == 0
            ? _cachedHasWorldTransform ??= ResolveWorldTransformPresence()
            : ResolveWorldTransformPresence();

        private bool ResolveWorldTransformPresence() =>
            (VisualParent?.HasWorldTransform ?? false) || RenderTransform != null;

        private void InvalidateGlobalPosition()
        {
            // A cached descendant has already read its parent's cached position.
            if (!_cachedGlobalPosition.HasValue) return;
            _cachedGlobalPosition = null;
            foreach (var child in _visualChildren) child.InvalidateGlobalPosition();
        }

        private void InvalidateWorldTransformPresence()
        {
            if (!_cachedHasWorldTransform.HasValue) return;
            _cachedHasWorldTransform = null;
            foreach (var child in _visualChildren) child.InvalidateWorldTransformPresence();
        }

        public event EventHandler LayoutChanged;
        public event PropertyChangedEventHandler PropertyChanged;
        public event EventHandler MouseEntered;
        public event EventHandler MouseExited;
        public event EventHandler FocusEntered;
        public event EventHandler FocusExited;
        public event EventHandler Attached;
        public event EventHandler Detached;
        public event EventHandler EnabledChanged;
        public event EventHandler<ControlPseudoStateChangedEventArgs> PseudoStateChanged;
        public event EventHandler NameChanged;
        public event EventHandler<DataContextChangedEventArgs> DataContextChanged;
        public event EventHandler<ControlParentChangedEventArgs> ParentChanged;
        public event EventHandler<BringIntoViewRequestedEventArgs> BringIntoViewRequested;
        public event EventHandler<AccessibilityChangedEventArgs> AccessibilityChanged;
        public event Action<Control, Control> ChildAdded;
        public event Action<Control, Control> ChildRemoved;
        internal event Action<Control, Control> VisualChildAdded;
        internal event Action<Control, Control> VisualChildRemoved;
        /// <summary>Raised when this control supplies drag data after the pointer passes the drag threshold.</summary>
        public event Action<Control, object> DragStarted;
        /// <summary>Raised when a drag started by this control ends; the boolean indicates whether it was accepted.</summary>
        public event Action<Control, bool> DragEnded;

        public virtual void AddChild(Control child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child == this) throw new InvalidOperationException("A control cannot be its own child.");
            for (var ancestor = this; ancestor != null; ancestor = ancestor.VisualParent)
                if (ancestor == child) throw new InvalidOperationException("A control cannot be added below one of its descendants.");
            child.RemoveFromParent();
            var previousDataContext = child.DataContext;
            _children.Add(child);
            child.Parent = this;
            AddVisualChildCore(child, this);
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            ChildAdded?.Invoke(this, child);
            QueueLayout();
        }

        protected virtual AccessibilityPeer CreateAccessibilityPeer() => new AccessibilityPeer(this);

        /// <summary>
        /// Performs one advertised accessibility action, returning whether it was handled.
        /// <para>
        /// Overrides must route through the same code the corresponding real input runs, never a
        /// parallel implementation. An invoked press that takes a shortcut would make a test pass
        /// while telling you nothing about whether a person clicking the thing works.
        /// </para>
        /// </summary>
        public virtual bool PerformAccessibilityAction(AccessibilityActions action, object argument = null)
        {
            if (action != AccessibilityActions.Focus) return false;
            if (FocusMode == FocusMode.None || !IsEffectivelyEnabled || !IsRendered) return false;

            GrabFocus();
            return true;
        }

        public virtual IReadOnlyList<AccessibilityPeer> GetAccessibilityChildren()
        {
            if (_children.Count == 0) return Array.Empty<AccessibilityPeer>();
            var peers = new AccessibilityPeer[_children.Count];
            for (var index = 0; index < _children.Count; index++) peers[index] = _children[index].AccessibilityPeer;
            return peers;
        }

        public bool RemoveChild(Control child)
        {
            if (child == null || !_children.Remove(child)) return false;
            var previousDataContext = child.DataContext;
            var previousLogicalParent = child.Parent;
            child.Parent = null;
            if (child.VisualParent != null) child.VisualParent.RemoveVisualChildCore(child, previousLogicalParent);
            else child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(previousLogicalParent, null, null, null, child.InheritanceParent, null));
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            ChildRemoved?.Invoke(this, child);
            QueueLayout();
            return true;
        }

        internal void AddVisualChild(Control child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child.Parent != null) throw new InvalidOperationException("A logical child cannot also be attached as a projected visual child.");
            child.RemoveFromParent();
            var previousDataContext = child.DataContext;
            AddVisualChildCore(child, this);
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            QueueLayout();
        }

        internal void AddVisualChild(Control child, Control inheritanceParent)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (inheritanceParent == null) throw new ArgumentNullException(nameof(inheritanceParent));
            if (child.Parent != null) throw new InvalidOperationException("A logical child cannot also be attached as a generated visual child.");
            child.RemoveFromParent();
            var previousDataContext = child.DataContext;
            AddVisualChildCore(child, inheritanceParent);
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            QueueLayout();
        }

        internal bool RemoveVisualChild(Control child)
        {
            if (child == null || child.VisualParent != this) return false;
            var previousDataContext = child.DataContext;
            RemoveVisualChildCore(child, child.Parent);
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            QueueLayout();
            return true;
        }

        internal void MoveVisualChild(Control child, int toIndex)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            var fromIndex = _visualChildren.IndexOf(child);
            if (fromIndex < 0) throw new ArgumentException("The control is not a visual child of this control.", nameof(child));
            if (toIndex < 0 || toIndex >= _visualChildren.Count) throw new ArgumentOutOfRangeException(nameof(toIndex));
            if (fromIndex == toIndex) return;
            _visualChildren.RemoveAt(fromIndex);
            _visualChildren.Insert(toIndex, child);
            foreach (var sibling in _visualChildren) sibling._treeOrder = ++_nextChildOrder;
            _childOrderDirty = true;
            QueueLayout();
        }

        internal void ProjectVisualChild(Control child)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child.Parent == null) throw new InvalidOperationException("A projected visual child must retain a logical owner.");
            if (child.VisualParent == this) return;
            for (var ancestor = this; ancestor != null; ancestor = ancestor.VisualParent)
                if (ancestor == child) throw new InvalidOperationException("A control cannot create a visual cycle.");
            var inheritanceParent = child.Parent;
            for (var ancestor = inheritanceParent; ancestor != null; ancestor = ancestor.InheritanceParent)
                if (ancestor == child) throw new InvalidOperationException("A control cannot create an inheritance cycle.");

            var previousDataContext = child.DataContext;
            var previousVisualParent = child.VisualParent;
            var previousInheritanceParent = child.InheritanceParent;
            var previousInheritedStates = child.CaptureInheritedStates();
            var previousGeometry = child.CaptureGeometryStates();
            if (previousVisualParent != null)
            {
                previousVisualParent._visualChildren.Remove(child);
                previousVisualParent._childOrderDirty = true;
                previousVisualParent.NotifyProjectionRemoval(child);
                previousVisualParent.QueueLayout();
            }
            _visualChildren.Add(child);
            child.VisualParent = this;
            if (previousInheritanceParent != inheritanceParent)
            {
                previousInheritanceParent?._inheritanceChildren.Remove(child);
                inheritanceParent._inheritanceChildren.Add(child);
            }
            child.InheritanceParent = inheritanceParent;
            child._treeOrder = ++_nextChildOrder;
            _childOrderDirty = true;
            child.SetContext(Context);
            child.NotifyInheritedDataContextChanged(previousDataContext, child.DataContext);
            child.NotifyInheritedStateChanges(previousInheritedStates);
            child.NotifyGeometryChanges(previousGeometry);
            child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(child.Parent, child.Parent, previousVisualParent, this, previousInheritanceParent, inheritanceParent));
            child.NotifyInheritanceAncestryChanged();
            VisualChildAdded?.Invoke(this, child);
            QueueLayout();
        }

        private void NotifyProjectionRemoval(Control child)
        {
            var removed = VisualChildRemoved;
            if (removed == null) return;

            // The child still points to this parent during the removal notification, but is
            // already absent from the child list that normally propagates cache invalidation.
            _projectionRemovalNotifications++;
            try { removed(this, child); }
            finally { _projectionRemovalNotifications--; }
        }

        private void AddVisualChildCore(Control child, Control inheritanceParent)
        {
            var previousVisualParent = child.VisualParent;
            var previousInheritanceParent = child.InheritanceParent;
            var previousInheritedStates = child.CaptureInheritedStates();
            var previousGeometry = child.CaptureGeometryStates();
            for (var ancestor = this; ancestor != null; ancestor = ancestor.VisualParent)
                if (ancestor == child) throw new InvalidOperationException("A control cannot create a visual cycle.");
            for (var ancestor = inheritanceParent; ancestor != null; ancestor = ancestor.InheritanceParent)
                if (ancestor == child) throw new InvalidOperationException("A control cannot create an inheritance cycle.");
            _visualChildren.Add(child);
            child.VisualParent = this;
            previousInheritanceParent?._inheritanceChildren.Remove(child);
            inheritanceParent._inheritanceChildren.Add(child);
            child.InheritanceParent = inheritanceParent;
            child._treeOrder = ++_nextChildOrder;
            _childOrderDirty = true;
            child.SetContext(Context);
            child.NotifyInheritedStateChanges(previousInheritedStates);
            child.NotifyGeometryChanges(previousGeometry);
            child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(null, child.Parent, previousVisualParent, this, previousInheritanceParent, inheritanceParent));
            child.NotifyInheritanceAncestryChanged();
            VisualChildAdded?.Invoke(this, child);
        }

        private void RemoveVisualChildCore(Control child, Control previousLogicalParent)
        {
            if (!_visualChildren.Remove(child)) return;
            var previousVisualParent = child.VisualParent;
            var previousInheritanceParent = child.InheritanceParent;
            var previousInheritedStates = child.CaptureInheritedStates();
            var previousGeometry = child.CaptureGeometryStates();
            child.VisualParent = null;
            previousInheritanceParent?._inheritanceChildren.Remove(child);
            child.InheritanceParent = null;
            _childOrderDirty = true;
            child.SetContext(null);
            child.NotifyInheritedStateChanges(previousInheritedStates);
            child.NotifyGeometryChanges(previousGeometry);
            child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(previousLogicalParent, child.Parent, previousVisualParent, null, previousInheritanceParent, null));
            child.NotifyInheritanceAncestryChanged();
            VisualChildRemoved?.Invoke(this, child);
        }

        private void NotifyInheritanceAncestryChanged()
        {
            var visited = _ancestryVisitBuffer ?? new HashSet<Control>();
            // A ParentChanged handler can mutate another tree synchronously.
            // Give each active traversal exclusive use of its visit set.
            _ancestryVisitBuffer = null;
            try
            {
                NotifyAncestryChanged(visited);
            }
            finally
            {
                // Do not retain a large screen's capacity on the UI thread.
                if (visited.Count <= 256)
                {
                    visited.Clear();
                    _ancestryVisitBuffer = visited;
                }
            }
        }

        private void NotifyAncestryChanged(HashSet<Control> visited)
        {
            foreach (var child in _visualChildren)
            {
                if (!visited.Add(child)) continue;
                child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(child.Parent, child.Parent, child.VisualParent, child.VisualParent, child.InheritanceParent, child.InheritanceParent, true));
                child.NotifyAncestryChanged(visited);
            }
            foreach (var child in _inheritanceChildren)
            {
                if (!visited.Add(child)) continue;
                child.ParentChanged?.Invoke(child, new ControlParentChangedEventArgs(child.Parent, child.Parent, child.VisualParent, child.VisualParent, child.InheritanceParent, child.InheritanceParent, true));
                child.NotifyAncestryChanged(visited);
            }
        }

        void IAddChild.AddChild(object child) => AddChild((Control)child);

        public void ClearDataContext()
        {
            if (!_hasLocalDataContext) return;
            var previous = DataContext;
            _dataContext = null;
            _hasLocalDataContext = false;
            OnPropertyChanged(nameof(HasLocalDataContext));
            NotifyDataContextChanged(previous, DataContext);
        }

        public bool TryFindResource(string key, out object value)
        {
            if (Resources.TryFind(key, out value)) return true;
            if (InheritanceParent != null) return InheritanceParent.TryFindResource(key, out value);
            if (Context != null) return Context.Resources.TryFind(key, out value);
            value = null;
            return false;
        }

        public T FindName<T>(string name) where T : class => NameScope.GetNameScope(this)?.Find<T>(name);

        private void NotifyDataContextChanged(object previous, object current)
        {
            if (ReferenceEquals(previous, current)) return;
            DataContextChanged?.Invoke(this, new DataContextChangedEventArgs(previous, current));
            OnPropertyChanged(nameof(DataContext));
            foreach (var child in _inheritanceChildren)
                child.NotifyInheritedDataContextChanged(previous, current);
        }

        private void NotifyInheritedDataContextChanged(object previous, object current)
        {
            if (_hasLocalDataContext || ReferenceEquals(previous, current)) return;
            DataContextChanged?.Invoke(this, new DataContextChangedEventArgs(previous, current));
            OnPropertyChanged(nameof(DataContext));
            foreach (var child in _inheritanceChildren)
                child.NotifyInheritedDataContextChanged(previous, current);
        }

        /// <summary>Moves an existing child to a different sibling index without changing its parent or UI context.</summary>
        public void MoveChild(Control child, int toIndex)
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            var fromIndex = _children.IndexOf(child);
            if (fromIndex < 0) throw new ArgumentException("The control is not a child of this control.", nameof(child));
            if (toIndex < 0 || toIndex >= _children.Count) throw new ArgumentOutOfRangeException(nameof(toIndex));
            if (fromIndex == toIndex) return;
            _children.RemoveAt(fromIndex);
            _children.Insert(toIndex, child);
            foreach (var sibling in _children) sibling._treeOrder = ++_nextChildOrder;
            _childOrderDirty = true;
            QueueLayout();
        }

        public void RemoveFromParent()
        {
            if (Parent != null) Parent.RemoveChild(this);
            else VisualParent?.RemoveVisualChild(this);
        }

        public Control GetNodeOrNull(string name)
        {
            foreach (var child in _children)
            {
                if (child.Name == name) return child;
                var nested = child.GetNodeOrNull(name);
                if (nested != null) return nested;
            }
            return null;
        }

        /// <summary>Sets a local StyleBox override, equivalent to Godot's add_theme_style_override.</summary>
        public void AddThemeStyleOverride(string itemName, StyleBox styleBox)
        {
            if (string.IsNullOrWhiteSpace(itemName)) throw new ArgumentException("A theme item name is required.", nameof(itemName));
            if (styleBox == null) _styleOverrides.Remove(itemName); else _styleOverrides[itemName] = styleBox;
        }
        public void RemoveThemeStyleOverride(string itemName)
        {
            if (itemName != null) _styleOverrides.Remove(itemName);
        }
        public StyleBox GetThemeStyleBox(string itemName)
        {
            if (itemName == null) return null;
            if (_styleOverrides.TryGetValue(itemName, out var local)) return local;
            var typeNames = GetThemeTypeNames();
            for (var control = this; control != null; control = control.InheritanceParent)
            {
                var style = control.ThemeOverride?.GetStyleBox(itemName, typeNames);
                if (style != null) return style;
            }
            return Context?.Theme.GetStyleBox(itemName, typeNames);
        }

        /// <summary>Adds a local decorative theme-icon override. Existing content-icon properties are unaffected.</summary>
        public void AddThemeIconOverride(string itemName, ThemeIcon icon)
        {
            if (string.IsNullOrWhiteSpace(itemName)) throw new ArgumentException("A theme item name is required.", nameof(itemName));
            _iconOverrides[itemName] = icon;
        }
        /// <summary>Removes a local icon override so theme inheritance becomes visible again.</summary>
        public void RemoveThemeIconOverride(string itemName)
        {
            if (itemName != null) _iconOverrides.Remove(itemName);
        }
        /// <summary>Suppresses a decorative theme icon on this control without affecting content icons.</summary>
        public void SuppressThemeIcon(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName)) throw new ArgumentException("A theme item name is required.", nameof(itemName));
            _iconOverrides[itemName] = null;
        }
        /// <summary>Resolves a decorative icon from local overrides, ancestor themes, and the context theme.</summary>
        public ThemeIcon? GetThemeIcon(string itemName) => GetThemeIcon(itemName, null);
        protected ThemeIcon? GetThemeIcon(string itemName, string preferredTypeName)
        {
            if (itemName == null) return null;
            if (_iconOverrides.TryGetValue(itemName, out var local)) return local;
            var typeNames = GetThemeTypeNames(preferredTypeName);
            for (var control = this; control != null; control = control.InheritanceParent)
                if (control.ThemeOverride != null && control.ThemeOverride.TryGetIcon(itemName, typeNames, out var inherited)) return inherited;
            if (Context?.Theme.TryGetIcon(itemName, typeNames, out var contextual) == true) return contextual;
            return Context?.TryGetDefaultThemeIcon(itemName, typeNames, out var fallback) == true ? fallback : null;
        }

        private IEnumerable<string> GetThemeTypeNames() => GetThemeTypeNames(null);
        private IEnumerable<string> GetThemeTypeNames(string preferredTypeName)
        {
            if (!string.IsNullOrEmpty(preferredTypeName)) yield return preferredTypeName;
            for (var type = GetType(); type != null && typeof(Control).IsAssignableFrom(type); type = type.BaseType)
            {
                if (type.Name == preferredTypeName) continue;
                yield return type.Name;
            }
        }

        private static Side Opposite(Side side) => (Side)(((int)side + 2) % 4);

        private float GetAnchorRaw(Side side)
        {
            switch (side)
            {
                case Side.Left: return AnchorLeft;
                case Side.Top: return AnchorTop;
                case Side.Right: return AnchorRight;
                default: return AnchorBottom;
            }
        }

        private void SetAnchorRaw(Side side, float value)
        {
            switch (side)
            {
                case Side.Left: if (AnchorLeft != value) { AnchorLeft = value; OnPropertyChanged(nameof(AnchorLeft)); } break;
                case Side.Top: if (AnchorTop != value) { AnchorTop = value; OnPropertyChanged(nameof(AnchorTop)); } break;
                case Side.Right: if (AnchorRight != value) { AnchorRight = value; OnPropertyChanged(nameof(AnchorRight)); } break;
                case Side.Bottom: if (AnchorBottom != value) { AnchorBottom = value; OnPropertyChanged(nameof(AnchorBottom)); } break;
            }
        }

        private float GetOffsetRaw(Side side)
        {
            switch (side)
            {
                case Side.Left: return OffsetLeft;
                case Side.Top: return OffsetTop;
                case Side.Right: return OffsetRight;
                default: return OffsetBottom;
            }
        }

        private void SetOffsetRaw(Side side, float value)
        {
            switch (side)
            {
                case Side.Left: if (OffsetLeft != value) { OffsetLeft = value; OnPropertyChanged(nameof(OffsetLeft)); } break;
                case Side.Top: if (OffsetTop != value) { OffsetTop = value; OnPropertyChanged(nameof(OffsetTop)); } break;
                case Side.Right: if (OffsetRight != value) { OffsetRight = value; OnPropertyChanged(nameof(OffsetRight)); } break;
                case Side.Bottom: if (OffsetBottom != value) { OffsetBottom = value; OnPropertyChanged(nameof(OffsetBottom)); } break;
            }
        }

        /// <summary>
        /// Matches Godot's Control::set_anchor exactly: by default (<paramref name="keepOffset"/> false) the offset is
        /// recomputed so the control's resolved position does not jump when only the anchor changes, an anchor is never
        /// allowed to cross its opposite anchor (clamped to it, or pushing the opposite anchor along when
        /// <paramref name="pushOppositeAnchor"/> is set), and geometry is refreshed via <see cref="QueueLayout"/>.
        /// </summary>
        public void SetAnchor(Side side, float anchor, bool keepOffset = false, bool pushOppositeAnchor = false)
        {
            anchor = MathHelper.Clamp(anchor, 0, 1);
            var parentRange = VisualParent != null ? ((side == Side.Left || side == Side.Right) ? VisualParent.Size.X : VisualParent.Size.Y) : 0f;
            var oppositeSide = Opposite(side);
            var previousPos = GetOffsetRaw(side) + GetAnchorRaw(side) * parentRange;
            var previousOppositePos = GetOffsetRaw(oppositeSide) + GetAnchorRaw(oppositeSide) * parentRange;

            SetAnchorRaw(side, anchor);

            var crossed = (side == Side.Left || side == Side.Top)
                ? GetAnchorRaw(side) > GetAnchorRaw(oppositeSide)
                : GetAnchorRaw(side) < GetAnchorRaw(oppositeSide);
            if (crossed)
            {
                if (pushOppositeAnchor) SetAnchorRaw(oppositeSide, GetAnchorRaw(side));
                else SetAnchorRaw(side, GetAnchorRaw(oppositeSide));
            }

            if (!keepOffset)
            {
                SetOffsetRaw(side, previousPos - GetAnchorRaw(side) * parentRange);
                if (pushOppositeAnchor) SetOffsetRaw(oppositeSide, previousOppositePos - GetAnchorRaw(oppositeSide) * parentRange);
            }

            QueueLayout();
        }

        public void SetOffset(Side side, float offset)
        {
            SetOffsetRaw(side, offset);
            QueueLayout();
        }

        public void SetAnchorsAndOffsets(float left, float top, float right, float bottom)
        {
            SetAnchorRaw(Side.Left, MathHelper.Clamp(left, 0, 1)); SetAnchorRaw(Side.Top, MathHelper.Clamp(top, 0, 1));
            SetAnchorRaw(Side.Right, MathHelper.Clamp(right, 0, 1)); SetAnchorRaw(Side.Bottom, MathHelper.Clamp(bottom, 0, 1));
            SetOffsetRaw(Side.Left, 0); SetOffsetRaw(Side.Top, 0); SetOffsetRaw(Side.Right, 0); SetOffsetRaw(Side.Bottom, 0);
            QueueLayout();
        }

        private bool _eventAccepted;
        /// <summary>
        /// Matches Godot's Control::accept_event(): marks the current input event as handled for just this one
        /// dispatch, stopping propagation to ancestors independent of <see cref="MouseFilter"/> (which only governs
        /// every future event). Unlike setting <see cref="MouseFilter"/> to Stop, this does not affect later events.
        /// </summary>
        protected void AcceptEvent() => _eventAccepted = true;
        /// <summary>Consumes and returns whether <see cref="AcceptEvent"/> was called since the last consume, for use by a single dispatch loop iteration.</summary>
        internal bool ConsumeEventAccepted()
        {
            if (!_eventAccepted) return false;
            _eventAccepted = false;
            return true;
        }

        public virtual Vector2 GetMinimumSize() => CustomMinimumSize;
        /// <summary>Returns this control's preferred size before minimum-size clamping, matching Godot's virtual get_desired_size().</summary>
        public virtual Vector2 GetDesiredSize() => Vector2.Zero;
        /// <summary>Returns this control's intrinsic maximum size; negative components are unbounded.</summary>
        public virtual Vector2 GetMaximumSize() => new Vector2(-1, -1);
        public Vector2 GetCombinedMaximumSize()
        {
            var maximum = GetMaximumSize();
            if (CustomMaximumSize.X >= 0) maximum.X = maximum.X >= 0 ? Math.Min(maximum.X, CustomMaximumSize.X) : CustomMaximumSize.X;
            if (CustomMaximumSize.Y >= 0) maximum.Y = maximum.Y >= 0 ? Math.Min(maximum.Y, CustomMaximumSize.Y) : CustomMaximumSize.Y;
            if (!float.IsPositiveInfinity(MaxWidth)) maximum.X = maximum.X >= 0 ? Math.Min(maximum.X, MaxWidth) : MaxWidth;
            if (!float.IsPositiveInfinity(MaxHeight)) maximum.Y = maximum.Y >= 0 ? Math.Min(maximum.Y, MaxHeight) : MaxHeight;
            return maximum;
        }
        /// <summary>Returns the desired size clamped to this control's minimum and combined maximum sizes.</summary>
        public Vector2 GetBoundDesiredSize()
        {
            var desired = Vector2.Max(GetDesiredSize(), GetMinimumSize());
            desired = Vector2.Max(desired, new Vector2(MinWidth, MinHeight));
            var hasWidth = !float.IsNaN(Width);
            var hasHeight = !float.IsNaN(Height);
            if (hasWidth) desired.X = Width;
            if (hasHeight) desired.Y = Height;
            if (!float.IsNaN(AspectRatio) && hasWidth != hasHeight)
            {
                if (hasWidth) desired.Y = desired.X / AspectRatio;
                else desired.X = desired.Y * AspectRatio;
            }
            var maximum = GetCombinedMaximumSize();
            if (maximum.X >= 0) desired.X = Math.Min(desired.X, maximum.X);
            if (maximum.Y >= 0) desired.Y = Math.Min(desired.Y, maximum.Y);
            desired = Vector2.Max(desired, new Vector2(MinWidth, MinHeight));
            return desired;
        }

        private static float ValidateDimension(float value, string parameterName, bool allowAutomatic)
        {
            if (allowAutomatic && float.IsNaN(value)) return value;
            if (!float.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(parameterName);
            return value;
        }

        private static float ValidateMaximum(float value, string parameterName)
        {
            if (float.IsPositiveInfinity(value)) return value;
            return ValidateDimension(value, parameterName, false);
        }
        public virtual bool ContainsPoint(Point point) => Bounds.Contains(point);
        internal bool ContainsComposedClipPoint(Point point)
        {
            if (ClipToBounds && !Bounds.Contains(point)) return false;
            return Clip == null || Clip.CreatePath(Size).ContainsPoint(point.ToVector2(), Matrix.CreateTranslation(GlobalPosition.X, GlobalPosition.Y, 0), Clip.FillRule);
        }
        internal bool TryTransformHitTestPoint(Point point, out Point transformedPoint)
        {
            if (RenderTransform == null)
            {
                transformedPoint = point;
                return true;
            }
            var transform = GetRenderTransformMatrix();
            if (MathF.Abs(transform.Determinant()) < float.Epsilon)
            {
                transformedPoint = default;
                return false;
            }
            var transformed = Vector2.Transform(point.ToVector2(), Matrix.Invert(transform));
            transformedPoint = new Point((int)MathF.Round(transformed.X), (int)MathF.Round(transformed.Y));
            return float.IsFinite(transformed.X) && float.IsFinite(transformed.Y);
        }
        internal Matrix GetRenderTransformMatrix()
        {
            if (RenderTransform == null) return Matrix.Identity;
            var origin = GlobalPosition + TransformOrigin * Size;
            return Matrix.CreateTranslation(-origin.X, -origin.Y, 0) * RenderTransform.Value * Matrix.CreateTranslation(origin.X, origin.Y, 0);
        }
        internal Matrix GetWorldRenderTransformMatrix()
        {
            if (!HasWorldTransform) return Matrix.Identity;
            var transform = Matrix.Identity;
            for (var control = this; control != null; control = control.VisualParent)
                if (control.RenderTransform != null)
                    transform *= control.GetRenderTransformMatrix();
            return transform;
        }

        private Rectangle GetBounds(Vector2 globalPosition) => new Rectangle(
            (int)MathF.Round(globalPosition.X), (int)MathF.Round(globalPosition.Y),
            (int)MathF.Round(Size.X), (int)MathF.Round(Size.Y));

        private Rectangle GetVisualBounds(Rectangle bounds)
        {
            if (!HasWorldTransform) return bounds;
            var transform = GetWorldRenderTransformMatrix();
            return transform == Matrix.Identity ? bounds : TransformBounds(bounds, transform);
        }
        internal virtual bool HitTestBeforeChildren(Point point) => false;
        /// <summary>Returns the tooltip at a global pointer position. Override to provide dynamic help text.</summary>
        public virtual string GetTooltip(Point position) => TooltipText;
        public void GrabFocus() => Context?.SetFocus(this);
        public void ReleaseFocus() { if (Context?.FocusedControl == this) Context.SetFocus(null); }
        public void BringIntoView(Rectangle? targetBounds = null)
        {
            var request = new BringIntoViewRequestedEventArgs(this, targetBounds ?? VisualBounds);
            for (var control = this; control != null && !request.Handled; control = control.VisualParent)
                control.BringIntoViewRequested?.Invoke(control, request);
        }
        /// <summary>Marks this control and every ancestor dirty, matching Godot's Control::update_minimum_size walking the full parent chain so a deeply nested size change reaches the root container.</summary>
        /// <summary>
        /// Whether this control still owes a layout pass. Part of the settle check: acting on a
        /// tree mid-layout reads bounds that are about to change.
        /// </summary>
        internal bool IsLayoutDirty => _layoutDirty;

        /// <summary>True when this control and everything under it have settled.</summary>
        internal bool IsSubtreeSettled()
        {
            if (_layoutDirty) return false;
            foreach (var child in _visualChildren)
                if (!child.IsSubtreeSettled()) return false;
            return true;
        }

        public void QueueLayout()
        {
            for (var control = this; control != null; control = control.VisualParent)
                control._layoutDirty = true;
        }

        internal Dictionary<Control, LayoutDirection> CaptureEffectiveLayoutDirections()
        {
            var values = new Dictionary<Control, LayoutDirection>();
            CaptureInheritedValues(this, control => control.EffectiveLayoutDirection, values);
            return values;
        }

        internal void MarkInheritedLayoutDirectionDirty(Dictionary<Control, LayoutDirection> previous)
        {
            foreach (var pair in previous)
            {
                pair.Key._layoutDirty = true;
                if (pair.Value != pair.Key.EffectiveLayoutDirection) pair.Key.OnPropertyChanged(nameof(EffectiveLayoutDirection));
            }
        }

        private bool SetValue<T>(ref T field, T value, string propertyName, bool queueLayout = false)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            if (queueLayout) QueueLayout();
            OnPropertyChanged(propertyName);
            return true;
        }

        private bool SetGeometryValue<T>(ref T field, T value, string propertyName, bool queueLayout = false)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            var previous = CaptureGeometryStates();
            field = value;
            if (propertyName == nameof(Position)) InvalidateGlobalPosition();
            if (propertyName == nameof(RenderTransform)) InvalidateWorldTransformPresence();
            if (queueLayout) QueueLayout();
            OnPropertyChanged(propertyName);
            NotifyGeometryChanges(previous);
            return true;
        }

        private GeometrySnapshot CaptureGeometryStates()
        {
            var root = new GeometryState(this);
            if (_visualChildren.Count == 0) return new GeometrySnapshot(root, null);

            var descendants = new List<(Control Control, GeometryState State)>(_visualChildren.Count);
            foreach (var child in _visualChildren)
                CaptureDescendantGeometry(child, descendants);
            return new GeometrySnapshot(root, descendants);
        }

        private static void CaptureDescendantGeometry(Control control, List<(Control Control, GeometryState State)> states)
        {
            states.Add((control, new GeometryState(control)));
            foreach (var child in control._visualChildren) CaptureDescendantGeometry(child, states);
        }

        private void NotifyGeometryChanges(GeometrySnapshot previous)
        {
            NotifyGeometryChange(previous.Root);
            if (previous.Descendants == null) return;
            foreach (var (control, state) in previous.Descendants)
                control.NotifyGeometryChange(state);
        }

        private void NotifyGeometryChange(GeometryState previous)
        {
            if (previous.Bounds != Bounds) OnPropertyChanged(nameof(Bounds));
            if (previous.GlobalPosition != GlobalPosition) OnPropertyChanged(nameof(GlobalPosition));
            // All three properties expose the same transformed rectangle. Compare it once.
            if (previous.VisualBounds != VisualBounds)
            {
                OnPropertyChanged(nameof(VisualBounds));
                OnPropertyChanged(nameof(FocusBounds));
                OnPropertyChanged(nameof(AccessibilityBounds));
            }
        }

        private Dictionary<Control, T> CaptureInheritedValues<T>(Func<Control, T> getValue)
        {
            var values = new Dictionary<Control, T>();
            CaptureInheritedValues(this, getValue, values);
            return values;
        }

        private static void CaptureInheritedValues<T>(Control control, Func<Control, T> getValue, Dictionary<Control, T> values)
        {
            values.Add(control, getValue(control));
            foreach (var child in control._inheritanceChildren) CaptureInheritedValues(child, getValue, values);
        }

        private static void NotifyInheritedValueChanges<T>(Dictionary<Control, T> previous, Func<Control, T> getValue, string propertyName)
        {
            foreach (var pair in previous)
                if (!EqualityComparer<T>.Default.Equals(pair.Value, getValue(pair.Key))) pair.Key.OnPropertyChanged(propertyName);
        }

        private InheritedStateSnapshot CaptureInheritedStates()
        {
            var root = new InheritedState(this);
            if (_inheritanceChildren.Count == 0) return new InheritedStateSnapshot(root, null);

            var descendants = new List<(Control, InheritedState)>(_inheritanceChildren.Count);
            foreach (var child in _inheritanceChildren) CaptureDescendantStates(child, descendants);
            return new InheritedStateSnapshot(root, descendants);
        }

        private static void CaptureDescendantStates(Control control, List<(Control Control, InheritedState State)> states)
        {
            states.Add((control, new InheritedState(control)));
            foreach (var child in control._inheritanceChildren) CaptureDescendantStates(child, states);
        }

        private void NotifyInheritedStateChanges(InheritedStateSnapshot previous)
        {
            NotifyInheritedStateChange(this, previous.Root);
            if (previous.Descendants == null) return;
            foreach (var (control, state) in previous.Descendants) NotifyInheritedStateChange(control, state);
        }

        private static void NotifyInheritedStateChange(Control control, InheritedState state)
        {
            if (state.IsEffectivelyEnabled != control.IsEffectivelyEnabled)
            {
                control.OnPropertyChanged(nameof(IsEffectivelyEnabled));
                control.NotifyPseudoStateChanged("disabled");
            }
            if (state.Foreground != control.Foreground) control.OnPropertyChanged(nameof(Foreground));
            if (!ReferenceEquals(state.FontFamily, control.FontFamily)) control.OnPropertyChanged(nameof(FontFamily));
            if (state.FontSize != control.FontSize) control.OnPropertyChanged(nameof(FontSize));
            if (state.FontWeight != control.FontWeightState)
            {
                control.QueueLayout();
                control.OnPropertyChanged(nameof(FontWeight));
            }
            if (state.FontStyle != control.FontStyle) control.OnPropertyChanged(nameof(FontStyle));
            if (state.FontStretch != control.FontStretch) control.OnPropertyChanged(nameof(FontStretch));
            if (state.Language != control.Language) control.OnPropertyChanged(nameof(Language));
            if (state.LayoutDirection != control.EffectiveLayoutDirection) control.OnPropertyChanged(nameof(EffectiveLayoutDirection));
            if (state.PixelSnapping != control.IsPixelSnappingEnabled) control.OnPropertyChanged(nameof(IsPixelSnappingEnabled));
            if (state.Cursor != control.EffectiveCursor) control.OnPropertyChanged(nameof(EffectiveCursor));
        }

        private readonly record struct InheritedStateSnapshot(InheritedState Root,
            List<(Control Control, InheritedState State)> Descendants);

        private readonly struct InheritedState
        {
            public InheritedState(Control control)
            {
                IsEffectivelyEnabled = control.IsEffectivelyEnabled;
                Foreground = control.Foreground;
                FontFamily = control.FontFamily;
                FontSize = control.FontSize;
                FontWeight = control.FontWeightState;
                FontStyle = control.FontStyle;
                FontStretch = control.FontStretch;
                Language = control.Language;
                LayoutDirection = control.EffectiveLayoutDirection;
                PixelSnapping = control.IsPixelSnappingEnabled;
                Cursor = control.EffectiveCursor;
            }

            public bool IsEffectivelyEnabled { get; }
            public Color? Foreground { get; }
            public UIFontFamily FontFamily { get; }
            public float FontSize { get; }
            public (UIFontWeight Face, int Css) FontWeight { get; }
            public UIFontStyle FontStyle { get; }
            public UIFontStretch FontStretch { get; }
            public string Language { get; }
            public LayoutDirection LayoutDirection { get; }
            public bool PixelSnapping { get; }
            public Cursor Cursor { get; }
        }

        private readonly record struct GeometrySnapshot(GeometryState Root,
            List<(Control Control, GeometryState State)> Descendants);

        private readonly struct GeometryState
        {
            public GeometryState(Control control)
            {
                GlobalPosition = control.GlobalPosition;
                Bounds = control.GetBounds(GlobalPosition);
                VisualBounds = control.GetVisualBounds(Bounds);
            }

            public Rectangle Bounds { get; }
            public Vector2 GlobalPosition { get; }
            public Rectangle VisualBounds { get; }
        }

        private void ClassesChanged(object sender, EventArgs args) => OnPropertyChanged(nameof(Classes));

        private void ThemeStyleOverridesChanged()
        {
            MarkThemeDirty();
            QueueLayout();
            OnPropertyChanged(nameof(ThemeStyleOverrides));
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            AccessibilityChanged?.Invoke(this, new AccessibilityChangedEventArgs(propertyName));
        }

        internal void MarkDisplayScaleLayoutDirty()
        {
            if (this is IDisplayScaleLayout) _layoutDirty = true;
            foreach (var child in _visualChildren) child.MarkDisplayScaleLayoutDirty();
        }

        private sealed class ObservableStyleDictionary : IDictionary<string, StyleBox>
        {
            private readonly Dictionary<string, StyleBox> _values = new Dictionary<string, StyleBox>(StringComparer.Ordinal);
            private readonly Action _changed;

            public ObservableStyleDictionary(Action changed) => _changed = changed;
            public StyleBox this[string key]
            {
                get => _values[key];
                set
                {
                    if (_values.TryGetValue(key, out var current) && ReferenceEquals(current, value)) return;
                    _values[key] = value;
                    _changed();
                }
            }
            public ICollection<string> Keys => _values.Keys;
            public ICollection<StyleBox> Values => _values.Values;
            public int Count => _values.Count;
            public bool IsReadOnly => false;
            public void Add(string key, StyleBox value) { _values.Add(key, value); _changed(); }
            public void Add(KeyValuePair<string, StyleBox> item) { ((ICollection<KeyValuePair<string, StyleBox>>)_values).Add(item); _changed(); }
            public void Clear() { if (_values.Count == 0) return; _values.Clear(); _changed(); }
            public bool Contains(KeyValuePair<string, StyleBox> item) => ((ICollection<KeyValuePair<string, StyleBox>>)_values).Contains(item);
            public bool ContainsKey(string key) => _values.ContainsKey(key);
            public void CopyTo(KeyValuePair<string, StyleBox>[] array, int arrayIndex) => ((ICollection<KeyValuePair<string, StyleBox>>)_values).CopyTo(array, arrayIndex);
            public IEnumerator<KeyValuePair<string, StyleBox>> GetEnumerator() => _values.GetEnumerator();
            public bool Remove(string key) { if (!_values.Remove(key)) return false; _changed(); return true; }
            public bool Remove(KeyValuePair<string, StyleBox> item) { if (!((ICollection<KeyValuePair<string, StyleBox>>)_values).Remove(item)) return false; _changed(); return true; }
            public bool TryGetValue(string key, out StyleBox value) => _values.TryGetValue(key, out value);
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        internal void MarkThemeDirty()
        {
            _layoutDirty = true;
            OnThemeChanged();
            foreach (var child in _inheritanceChildren) child.MarkThemeDirty();
        }

        protected virtual void OnThemeChanged() { }

        internal ControlTemplate ResolveThemeControlTemplate()
        {
            var controlType = GetType();
            for (var control = this; control != null; control = control.InheritanceParent)
            {
                var template = control.ThemeOverride?.GetControlTemplate(controlType);
                if (template != null) return template;
            }
            return Context?.Theme.GetControlTemplate(controlType);
        }

        private void ThemeOverrideChanged(object sender, EventArgs args)
        {
            Context?.TextLayoutEngine.Clear();
            MarkThemeDirty();
            QueueLayout();
        }

        /// <summary>
        /// The font for a highlighted state of toolkit-drawn text, or <paramref name="normal"/> when the theme asks for no change
        /// or the control carries its own font.
        /// </summary>
        internal UIFont ResolveHighlightedFont(UIFontSelection local, UIFontSelection highlighted, UIFont normal,
            UIFontFamily fontFamily = null, float fontSize = 0)
        {
            var weight = Context?.Theme.HighlightedFontWeight;
            if (!weight.HasValue || normal == null || local.UIFont != null || local.SpriteFont != null) return normal;
            return ResolveFont(highlighted, fontFamily, fontSize, weight.Value) ?? normal;
        }

        internal UIFont ResolveFont(UIFontSelection selection, UIFontFamily fontFamily = null, float fontSize = 0,
            UIFontWeight weight = UIFontWeight.Normal, UIFontStyle style = UIFontStyle.Normal, UIFontStretch stretch = UIFontStretch.Normal)
        {
            List<Theme> themes = null;
            for (var control = this; control != null; control = control.InheritanceParent)
                if (control.ThemeOverride != null) (themes ??= new List<Theme>()).Add(control.ThemeOverride);
            List<Theme> inherited = null;
            var effective = Context?.Theme;
            for (var index = (themes?.Count ?? 0) - 1; index >= 0; index--)
            {
                var theme = themes[index];
                if (theme.Parent == null && effective != null) { theme.SetInheritedParent(effective); (inherited ??= new List<Theme>()).Add(theme); }
                effective = theme;
            }
            try
            {
                var variationWeight = FontVariationWeight;
                var cssWeight = EffectiveCssFontWeight;
                if (float.IsNaN(variationWeight) && cssWeight is not (0 or 400 or 700))
                    variationWeight = cssWeight;
                return selection.Resolve(effective, fontFamily, fontSize, weight, style, stretch, variationWeight);
            }
            finally
            {
                for (var index = (inherited?.Count ?? 0) - 1; index >= 0; index--) inherited[index].SetInheritedParent(null);
            }
        }

        internal void SetContext(UIContext context)
        {
            var previous = Context;
            ExceptionDispatchInfo failure = null;
            if (previous != context)
            {
                using var detachment = previous?.FrameRecorder?.Measure(UIWorkKind.Detachment) ?? default;
                using var attachment = context?.FrameRecorder?.Measure(UIWorkKind.Attachment) ?? default;
                if (previous != null)
                {
                    try { previous.ResetInteractionState(this); }
                    catch (Exception exception) { failure = ExceptionDispatchInfo.Capture(exception); }
                }
                Context = context;
                if (UsesViewportExtent)
                {
                    if (previous != null) previous.ViewportSizeChanged -= UpdateViewportExtent;
                    if (context != null) context.ViewportSizeChanged += UpdateViewportExtent;
                    QueueLayout();
                }
                try { OnContextChanged(previous, context); }
                catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
                if (previous != null)
                {
                    try { Detached?.Invoke(this, EventArgs.Empty); }
                    catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
                }
                try { ViewAttachment.ContextChanged(this, previous, context); }
                catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
                if (context != null)
                {
                    try { Attached?.Invoke(this, EventArgs.Empty); }
                    catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
                }
            }
            foreach (var child in _visualChildren.ToArray())
            {
                if (Context != context) break;
                if (child.VisualParent != this) continue;
                try { child.SetContext(context); }
                catch (Exception exception) { failure ??= ExceptionDispatchInfo.Capture(exception); }
            }
            failure?.Throw();
        }

        /// <summary>Called when this control enters, exits, or moves between retained UI contexts.</summary>
        protected virtual void OnContextChanged(UIContext previous, UIContext current) { }

        internal void SetTreeOrder(long order) => _treeOrder = order;
        internal long TreeOrder => _treeOrder;

        internal IReadOnlyList<Control> GetChildrenInDrawOrder()
        {
            if (!_childOrderDirty) return _childrenInDrawOrder ?? (IReadOnlyList<Control>)Array.Empty<Control>();
            _childOrderDirty = false;
            _childrenInDrawOrder?.Clear();
            if (_visualChildren.Count == 0) return Array.Empty<Control>();

            var children = _childrenInDrawOrder ??= new List<Control>(_visualChildren.Count);
            children.AddRange(_visualChildren);
            for (var index = 1; index < children.Count; index++)
            {
                if (CompareDrawOrder(children[index - 1], children[index]) <= 0) continue;
                children.Sort(CompareDrawOrder);
                break;
            }

            return children;
        }

        private static int CompareDrawOrder(Control left, Control right)
        {
            var zOrder = left.ZIndex.CompareTo(right.ZIndex);
            return zOrder != 0 ? zOrder : left._treeOrder.CompareTo(right._treeOrder);
        }

        internal IReadOnlyList<Control> VisualChildren => _visualChildren;

        internal void LayoutTree()
        {
            if (VisualParent != null && (AnchorLeft != 0 || AnchorTop != 0 || AnchorRight != 0 || AnchorBottom != 0 || OffsetLeft != 0 || OffsetTop != 0 || OffsetRight != 0 || OffsetBottom != 0))
            {
                var parentSize = VisualParent.Size;
                var newPosition = new Vector2(parentSize.X * AnchorLeft + OffsetLeft, parentSize.Y * AnchorTop + OffsetTop);
                var newSize = new Vector2(parentSize.X * AnchorRight + OffsetRight - newPosition.X, parentSize.Y * AnchorBottom + OffsetBottom - newPosition.Y);

                // Matches Godot's Control::_size_changed(): clamp each axis up to the combined minimum size,
                // compensating position per GrowDirection, then mirror horizontally under RTL — in that exact order.
                var minimumSize = GetMinimumSize();
                if (minimumSize.X > newSize.X)
                {
                    if (HGrowDirection == GrowDirection.Begin) newPosition.X += newSize.X - minimumSize.X;
                    else if (HGrowDirection == GrowDirection.Both) newPosition.X += 0.5f * (newSize.X - minimumSize.X);
                    newSize.X = minimumSize.X;
                }
                if (IsLayoutRtl()) newPosition.X = parentSize.X - newPosition.X - newSize.X;
                if (minimumSize.Y > newSize.Y)
                {
                    if (VGrowDirection == GrowDirection.Begin) newPosition.Y += newSize.Y - minimumSize.Y;
                    else if (VGrowDirection == GrowDirection.Both) newPosition.Y += 0.5f * (newSize.Y - minimumSize.Y);
                    newSize.Y = minimumSize.Y;
                }

                // Matches Godot's Container::_notification(NOTIFICATION_RESIZED) => queue_sort(): a control whose own
                // resolved size just changed (even purely from a parent resize, bypassing the Size setter's QueueLayout)
                // must re-arrange its own children this same pass, or nested containers go stale after any ancestor resize.
                var positionChanged = newPosition != _position;
                var sizeChanged = newSize != _size;
                GeometrySnapshot? previousGeometry = positionChanged || sizeChanged ? CaptureGeometryStates() : null;
                if (sizeChanged) _layoutDirty = true;
                _position = newPosition;
                _size = newSize;
                if (positionChanged) InvalidateGlobalPosition();
                if (positionChanged) OnPropertyChanged(nameof(Position));
                if (sizeChanged) OnPropertyChanged(nameof(Size));
                if (previousGeometry is { } previous) NotifyGeometryChanges(previous);
            }
            if (ShouldArrangeChildren())
            {
                if (Context?.FrameRecorder is { } metrics) metrics.ArrangedControls++;
                ArrangeChildren();
                _layoutDirty = false;
                LayoutChanged?.Invoke(this, EventArgs.Empty);
            }
            foreach (var child in _visualChildren) child.LayoutTree();
        }

        internal virtual bool ShouldArrangeChildren() => _layoutDirty;

        protected virtual void ArrangeChildren() { }
        internal virtual void Process(GameTime gameTime) { foreach (var child in _visualChildren) if (child.IsRendered) child.Process(gameTime); }
        internal void DrawTree(UIRenderContext context)
        {
            if ((Clip != null || ClipToBounds) && (Size.X <= 0 || Size.Y <= 0)) return;
            // An explicit outer clip bounds the entire paint tree, including overflowing
            // descendants. Effects, transforms and outlines can escape that clip.
            if ((Clip != null || ClipToBounds) && OutlineBrush == null && Effect == null && RenderTransform == null
                && context.IsOutsideActiveClip(Bounds)) return;
            context.PushTheme(ThemeOverride);
            try
            {
                var shader = ShaderEffect.Length == 0 ? null : Context?.ShaderEffects.Find(ShaderEffect);
                Action draw = () =>
                {
                    Draw(context);
                    if (shader != null && Context != null)
                        context.PaintShader(shader, (_shaderClock ??= new ShaderClock()).Sample(this, shader, Context.ShaderDraw));
                };
                if (Clip != null)
                {
                    var content = draw;
                    draw = () => context.DrawClipped(Clip.CreatePath(Size), Matrix.CreateTranslation(GlobalPosition.X, GlobalPosition.Y, 0), Bounds, content);
                }
                if (ClipToBounds)
                {
                    var content = draw;
                    draw = () =>
                    {
                        context.PushClip(Bounds);
                        try { content(); }
                        finally { context.PopClip(); }
                    };
                }
                var outlineOutset = shader?.Overflow ?? 0;
                if (OutlineBrush != null && OutlineWidth > 0 && float.IsFinite(OutlineWidth) && float.IsFinite(OutlineOffset))
                {
                    var outerExtent = OutlineWidth + OutlineOffset;
                    if (MathF.Abs(outerExtent) <= DrawingContextLimits.MaximumRenderTargetDimension)
                    {
                        outlineOutset = (int)MathF.Max(outlineOutset, MathF.Ceiling(outerExtent));
                        var content = draw;
                        draw = () => { content(); DrawOutline(context, outerExtent); };
                    }
                }
                if (OpacityMask != null)
                {
                    var content = draw;
                    draw = () => context.DrawOpacityMask(OpacityMask, GetPaintBounds(outlineOutset), content);
                }
                if (Effect != null)
                {
                    var content = draw;
                    draw = () => context.DrawEffect(Effect, GetPaintBounds(outlineOutset), content);
                }
                if (Opacity < 1)
                {
                    var content = draw;
                    draw = () => context.DrawOpacity(Opacity, GetPaintBounds(outlineOutset), content);
                }
                if (RenderTransform != null)
                {
                    var content = draw;
                    draw = () => context.DrawTransformed(GetRenderTransformMatrix(), GetPaintBounds(outlineOutset), content);
                }
                draw();
            }
            finally { context.PopTheme(); }
        }

        private Rectangle GetPaintBounds(int outlineOutset)
        {
            var bounds = Bounds;
            if (outlineOutset > 0) bounds.Inflate(outlineOutset, outlineOutset);
            return bounds;
        }

        private void DrawOutline(UIRenderContext context, float outerExtent)
        {
            var outerSize = Size + new Vector2(2 * outerExtent);
            if (outerSize.X <= 0 || outerSize.Y <= 0) return;
            var radius = OutlineRadius;
            var innerSize = Size + new Vector2(2 * OutlineOffset);
            var outerRadius = ExpandCornerRadii(outerExtent);
            var innerRadius = ExpandCornerRadii(OutlineOffset);
            var origin = GlobalPosition - new Vector2(outerExtent);
            if (radius != default && context.Theme.AntialiasRoundedBorders &&
                innerSize.X > 0 && innerSize.Y > 0 && OutlineBrush is SolidColorBrush solid &&
                (_outlinePaint ??= new FractionalBorderPaint()).TryDraw(context, origin, outerSize,
                    new Thickness(OutlineWidth), outerRadius, innerRadius, solid.Color * solid.Opacity, Color.Transparent))
                return;

            var outerPath = GeometryPaths.Rectangle(outerSize, outerRadius);
            if (innerSize.X > 0 && innerSize.Y > 0)
            {
                var innerPath = GeometryPaths.Rectangle(innerSize, innerRadius);
                var contours = new List<IReadOnlyList<Vector2>>(DrawingPathFlattener.Flatten(outerPath, Matrix.Identity, .25f));
                contours.AddRange(DrawingPathFlattener.Flatten(innerPath, Matrix.CreateTranslation(OutlineWidth, OutlineWidth, 0), .25f));
                outerPath = GeometryPaths.FromContours(contours);
            }
            context.Drawing.FillPath(outerPath, OutlineBrush, Bounds, Matrix.CreateTranslation(origin.X, origin.Y, 0), FillRule.EvenOdd);

            CornerRadius ExpandCornerRadii(float extent) => radius == default ? radius : new CornerRadius(
                MathF.Max(0, radius.TopLeft + extent), MathF.Max(0, radius.TopRight + extent),
                MathF.Max(0, radius.BottomRight + extent), MathF.Max(0, radius.BottomLeft + extent));
        }

        internal virtual void Draw(UIRenderContext context)
        {
            if (ClipContents) context.PushClip(Bounds);
            try { foreach (var child in GetChildrenInDrawOrder()) if (child.IsRendered) child.DrawTree(context); }
            finally { if (ClipContents) context.PopClip(); }
        }
        internal virtual void PointerEntered()
        {
            _isHovered = true;
            MouseEntered?.Invoke(this, EventArgs.Empty);
            NotifyPseudoStateChanged("hover");
        }
        internal virtual void PointerExited()
        {
            _isHovered = false;
            MouseExited?.Invoke(this, EventArgs.Empty);
            NotifyPseudoStateChanged("hover");
        }
        internal virtual void FocusGained()
        {
            _isFocused = true;
            FocusEntered?.Invoke(this, EventArgs.Empty);
            NotifyPseudoStateChanged("focus");
            NotifyFocusWithinAncestors();
        }
        internal virtual void FocusLost()
        {
            _isFocused = false;
            FocusExited?.Invoke(this, EventArgs.Empty);
            NotifyPseudoStateChanged("focus");
            NotifyFocusWithinAncestors();
        }
        protected void SetPseudoState(string state, bool active)
        {
            if (string.IsNullOrWhiteSpace(state)) throw new ArgumentException("A pseudo-state identifier is required.", nameof(state));
            if (active ? !_pseudoStates.Add(state) : !_pseudoStates.Remove(state)) return;
            NotifyPseudoStateChanged(state);
        }
        protected void NotifyPseudoStateChanged(string state) =>
            PseudoStateChanged?.Invoke(this, new ControlPseudoStateChangedEventArgs(state));

        private bool HasFocusedVisualDescendant()
        {
            for (var current = Context?.FocusedControl; current != null; current = StyleBoundary.GetOrdinaryParent(current))
                if (ReferenceEquals(current, this)) return true;
            return false;
        }

        private void NotifyFocusWithinAncestors()
        {
            for (var current = this; current != null; current = StyleBoundary.GetOrdinaryParent(current))
                current.NotifyPseudoStateChanged("focus-within");
        }
        /// <summary>
        /// A pointer press landed on this control, in global coordinates.
        /// <para>
        /// Protected as well as internal so a control defined outside this assembly can take part in
        /// pointer input. Without that, an app hosting its own drawing surface has to read raw mouse
        /// state instead, which bypasses hit-testing, modal gating and the injection side-channel —
        /// so such a surface cannot be driven by a test at all.
        /// </para>
        /// </summary>
        protected internal virtual void PointerPressed(Point position) { if (FocusMode != FocusMode.None) GrabFocus(); }
        /// <summary>Receives a physical pointer press. The primary button additionally routes through <see cref="PointerPressed"/> for compatibility with existing controls.</summary>
        internal virtual void PointerButtonPressed(Point position, PointerButton button) { if (button == PointerButton.Right) PointerRightPressed(position); }
        /// <summary>Receives a secondary/right pointer press. Controls that present a context menu can override this independently of primary activation.</summary>
        internal virtual void PointerRightPressed(Point position) { }
        /// <summary>Receives a physical pointer release at the current hit-tested position.</summary>
        internal virtual void PointerButtonReleased(Point position, PointerButton button) { }
        /// <summary>The pointer moved over this control, in global coordinates.</summary>
        protected internal virtual void PointerMoved(Point position) { }
        /// <summary>The pointer was released, with whether it was still inside this control.</summary>
        protected internal virtual void PointerReleased(Point position, bool isInside) { }
        internal virtual bool PointerWheel(int delta) => false;
        internal virtual bool ShortcutInput(Keys key, KeyboardState keyboard) => false;
        internal virtual void KeyPressed(Keys key) { }
        /// <summary>Notifies the focused control that a previously-pressed key was released. Purely additive over <see cref="KeyPressed"/>; most controls have no need to override it.</summary>
        internal virtual void KeyReleased(Keys key) { }
        internal virtual void CancelInput()
        {
            if (Context == null) return;
            foreach (var key in Context.CurrentKeyboardState.GetPressedKeys()) KeyReleased(key);
        }
        internal virtual void TextInput(char character) { }
        internal virtual void TextInput(string text)
        {
            foreach (var character in text) TextInput(character);
        }
        internal virtual void TextComposition(string text, int selectionStart, int selectionLength) { }
        /// <summary>Returns data to drag, or <see langword="null"/> to decline starting a drag.</summary>
        public virtual object GetDragData(Point position) => null;
        /// <summary>Returns whether this control accepts the supplied data at the screen position.</summary>
        public virtual bool CanDropData(Point position, object data) => false;
        /// <summary>Receives data accepted by <see cref="CanDropData"/>.</summary>
        public virtual void DropData(Point position, object data) { }
        internal void NotifyDragStarted(object data) => DragStarted?.Invoke(this, data);
        internal void NotifyDragEnded(bool succeeded) => DragEnded?.Invoke(this, succeeded);

        internal static Rectangle TransformBounds(Rectangle bounds, Matrix transform)
        {
            var topLeft = Vector2.Transform(new Vector2(bounds.Left, bounds.Top), transform);
            var topRight = Vector2.Transform(new Vector2(bounds.Right, bounds.Top), transform);
            var bottomRight = Vector2.Transform(new Vector2(bounds.Right, bounds.Bottom), transform);
            var bottomLeft = Vector2.Transform(new Vector2(bounds.Left, bounds.Bottom), transform);
            var minimum = Vector2.Min(Vector2.Min(topLeft, topRight), Vector2.Min(bottomRight, bottomLeft));
            var maximum = Vector2.Max(Vector2.Max(topLeft, topRight), Vector2.Max(bottomRight, bottomLeft));
            return new Rectangle(
                (int)MathF.Floor(minimum.X),
                (int)MathF.Floor(minimum.Y),
                Math.Max(0, (int)MathF.Ceiling(maximum.X) - (int)MathF.Floor(minimum.X)),
                Math.Max(0, (int)MathF.Ceiling(maximum.Y) - (int)MathF.Floor(minimum.Y)));
        }
    }

    public sealed class ControlPseudoStateChangedEventArgs : EventArgs
    {
        public ControlPseudoStateChangedEventArgs(string state) => State = state;
        public string State { get; }
        internal bool AllStatesChanged { get; init; }
    }

    public sealed class ControlParentChangedEventArgs : EventArgs
    {
        public ControlParentChangedEventArgs(Control previousParent, Control parent, Control previousVisualParent, Control visualParent, Control previousInheritanceParent, Control inheritanceParent, bool isAncestryInvalidation = false)
        {
            PreviousParent = previousParent;
            Parent = parent;
            PreviousVisualParent = previousVisualParent;
            VisualParent = visualParent;
            PreviousInheritanceParent = previousInheritanceParent;
            InheritanceParent = inheritanceParent;
            IsAncestryInvalidation = isAncestryInvalidation;
        }

        public Control PreviousParent { get; }
        public Control Parent { get; }
        public Control PreviousVisualParent { get; }
        public Control VisualParent { get; }
        public Control PreviousInheritanceParent { get; }
        public Control InheritanceParent { get; }
        public bool IsAncestryInvalidation { get; }
    }

    public sealed class BringIntoViewRequestedEventArgs : EventArgs
    {
        internal BringIntoViewRequestedEventArgs(Control target, Rectangle targetBounds)
        {
            Target = target ?? throw new ArgumentNullException(nameof(target));
            TargetBounds = targetBounds;
        }

        public Control Target { get; }
        public Rectangle TargetBounds { get; }
        public bool Handled { get; set; }
    }
}
