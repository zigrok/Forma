// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Security.Cryptography;

namespace Forma.Tests;

public sealed class CoverageEffectResourceTest
{
    // These hashes come from the decoded original shader resources.
    [TestCase("DirectX11", "B79D511A8A45178051F5F4900E1A73CA028806FF934E52BA90A6E5B745153F3A")]
    [TestCase("DirectX12", "37CC51459C7570EB2CF3E8B26D4B82CD5D892DBD6B6E252D323532105B361200")]
    [TestCase("OpenGL", "8E44A6B77E261AF3C89CB3093E3049513CA3987C6A7B9BF905862D357004250B")]
    [TestCase("Vulkan", "CD3DD7077B2ED3D046E553702E3475168B35E1876397893C08FFEEB23E67DF71")]
    public void MonoGameEmbedsTheCompiledShader(string backend, string sha256)
    {
        using var stream = typeof(Control).Assembly.GetManifestResourceStream($"Forma.Alpha8Coverage.{backend}.mgfxo");
        Assert.That(stream, Is.Not.Null);
        Assert.That(Convert.ToHexString(SHA256.HashData(stream!)), Is.EqualTo(sha256));
    }
}
