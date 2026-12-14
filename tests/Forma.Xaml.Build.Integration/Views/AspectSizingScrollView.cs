// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class AspectSizingScrollView : ScrollGeometryReplay
{
    public AspectSizingScrollView() => FormaXamlLoader.Load(this);
}

public sealed class AspectSizingScrollMutationView : ScrollGeometryReplay
{
    public AspectSizingScrollMutationView() => FormaXamlLoader.Load(this);
}

public sealed class ColumnFlexWidthView : ScrollGeometryReplay
{
    public ColumnFlexWidthView() => FormaXamlLoader.Load(this);
}

public sealed class RowFlexHeightView : ScrollGeometryReplay
{
    public RowFlexHeightView() => FormaXamlLoader.Load(this);
}

public sealed class WrappedFlexTextView : ScrollGeometryReplay
{
    public WrappedFlexTextView() => FormaXamlLoader.Load(this);
}

public sealed class PositionedClipView : ScrollGeometryReplay
{
    public PositionedClipView() => FormaXamlLoader.Load(this);
}
