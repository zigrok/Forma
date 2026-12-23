# Procedural control overlays

A MonoGame host can register a procedural shader once on its UI context
and select it from ordinary control styles. The control still paints its
normal background, content and focus indication. The shader paints a
rectangle over that content before the next sibling. It receives UVs from
0 to 1 across the expanded rectangle and does not sample the control.

For example, give a button the class `signal` and include these rules.

```css
button.signal:hover, button.signal:focus, button.signal:active {
  -f-ShaderEffect: halo;
}
```

Register before the first draw. Compile the effect for your graphics
profile and supply its bytes, or return null from the factory on a device
without a matching effect. Factories must create a fresh instance owned by
Forma. Do not return a shared ContentManager instance.

```csharp
ui.ShaderEffects.Register("halo",
    device => bytes == null ? null : new Effect(device, bytes),
    (fx, frame) =>
    {
        fx.Parameters["Extent"].SetValue(frame.Bounds.Size.ToVector2());
        fx.Parameters["Pulse"].SetValue(frame.Pressed ? 1f :
            .5f + .2f * MathF.Sin(frame.Time * 3));
    }, overflow: 8, blend: ShaderBlend.Screen);
```

A minimal shader for shader model 6 uses the SpriteBatch vertex convention.

```hlsl
cbuffer Parameters : register(b0) {
    float4x4 MatrixTransform;
    float2 Extent;
    float Pulse;
};
struct Vertex {
    float4 position : SV_Position;
    float2 uv : TEXCOORD0;
};
Vertex VS(float4 position : POSITION0, float4 color : COLOR0, float2 uv : TEXCOORD0) {
    Vertex output;
    output.position = mul(position, MatrixTransform);
    output.uv = uv;
    return output;
}
float4 PS(Vertex v) : SV_Target0 {
    float2 d = abs(v.uv - .5) * (Extent + 16) - Extent * .5;
    float edge = exp(-abs(max(d.x, d.y)) * .55);
    return float4(float3(.8, .4, .15) * edge * Pulse, 1);
}
technique Halo {
    pass P0 {
        VertexShader = compile vs_6_0 VS();
        PixelShader = compile ps_6_0 PS();
    }
}
```

The renderer sets MatrixTransform, applies display scale, preserves
ancestor scissor rectangles and honors clip, transform and opacity
composition. Overflow is measured in logical pixels on each side, from
0 through 256. It does not change layout or hit testing. Use zero overflow
for an inset effect. Screen blending preserves destination alpha. Alpha
uses premultiplied colors and Additive uses the runtime additive state.

Time, Age and PressAge are seconds. Age resets on effect changes and
reappearance. PressAge is float.MaxValue before the first press.
Reduced motion freezes Time at zero and reports settled ages of
float.MaxValue. Clamp ages before using them in unbounded shader math.
Pressed, Hovered and Focused remain live. A shader selected exclusively
during a press disappears when that state ends. Include hover or focus in
the rule for a release animation.

Both runtimes accept the same registrations. The MonoGame adapter draws
the overlay. FNA keeps the normal control paint without invoking the
factory or binder. Unknown names also preserve normal control paint.
Effects are cached per renderer and registration, and released on device
reset, device replacement or disposal. Register unique names and avoid
unbounded per-control registrations. Each active effect breaks batching.
