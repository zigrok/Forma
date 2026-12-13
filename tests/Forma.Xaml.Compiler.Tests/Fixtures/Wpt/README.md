# Fixed table column precedence

The Web Platform Tests source checks that a 50 px column wins over a conflicting 175 px first-cell width in a 200 px fixed-layout table. The test credits Microsoft as the author and Gérard Talbot as the reviewer. SHA-256 for the original file is c7d04ee29f0758b6a0b97f8b55df2697fa67088358ba921cc8b64866cd4b35ab. [Pinned WPT source](https://github.com/web-platform-tests/wpt/blob/1beb4dfc5458e59185d814add60107b0a48fdee3/css/CSS2/tables/fixed-table-layout-012.xht)

This adaptation uses the bound table's header for the competing cell width and inline width declarations for both inputs. It checks rendered header and body widths and alignment. Removing the explicit column width tests that the header width still takes effect. This verifies one adapted assertion in the bound-table layout and does not measure static HTML table rendering or the WPT screenshot.

The source fixture remains under the [upstream BSD-3-Clause license](LICENSE.md).

## Canvas clip restoration

The upstream Canvas test applies the same clip twice inside one save and restores once before filling the whole canvas. It expects an opaque green center pixel. The related Forma GPU test adds a second clip to its existing transformed replay case and checks pixels inside and outside the clip and after the replay. The single-clip case stays as a control. SHA-256 for the upstream page is dd9f7ecbb6fc66ef6e7091c1bb72081617dd516c1faf56b5e1320ee03a324623. [Pinned WPT source](https://github.com/web-platform-tests/wpt/blob/1beb4dfc5458e59185d814add60107b0a48fdee3/html/canvas/element/the-canvas-state/2d.state.saverestore.clip.2.html)

The original and its generated Canvas state source remain under the [upstream BSD-3-Clause license](LICENSE.md). The native test checks the equivalent saved state behavior using explicit paths and brushes.
