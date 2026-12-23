// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    public sealed partial class UIRenderContext
    {
        private Dictionary<ShaderEffects.Definition, Effect> _shaders;
        private BlendState _screenBlend;

        partial void DrawShader(ShaderEffects.Definition definition, ShaderFrame frame)
        {
            _shaders ??= new Dictionary<ShaderEffects.Definition, Effect>();
            if (!_shaders.TryGetValue(definition, out var effect))
            {
                try
                {
                    effect = definition.Create(GraphicsDevice);
                    if (effect != null && effect.Parameters["MatrixTransform"] == null)
                        throw new ArgumentException("A control shader must declare MatrixTransform.");
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
                {
                    ReportCompositorDiagnostic("Control shader unavailable: " + ex.Message);
                    effect?.Dispose();
                    effect = null;
                }
                _shaders.Add(definition, effect);
            }
            if (effect == null) return;

            definition.Bind(effect, frame);
            var blend = definition.Blend switch
            {
                ShaderBlend.Additive => BlendState.Additive,
                ShaderBlend.Screen => _screenBlend ??= new BlendState
                {
                    ColorSourceBlend = Blend.InverseDestinationColor,
                    ColorDestinationBlend = Blend.One,
                    AlphaSourceBlend = Blend.Zero,
                    AlphaDestinationBlend = Blend.One
                },
                _ => BlendState.AlphaBlend
            };
            _spriteBatch.End();
            try
            {
                BeginBatch(effect, blend);
                try { _spriteBatch.Draw(_pixel, frame.PaintBounds, Color.White); }
                finally { _spriteBatch.End(); }
            }
            finally { BeginBatch(); }
        }

        partial void ReleaseShaders()
        {
            if (_shaders != null)
            {
                foreach (var effect in _shaders.Values) effect?.Dispose();
                _shaders.Clear();
            }
            _screenBlend?.Dispose();
            _screenBlend = null;
        }
    }
}
