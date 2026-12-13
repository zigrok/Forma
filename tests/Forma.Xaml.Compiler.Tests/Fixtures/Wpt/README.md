# Fixed table column precedence

The Web Platform Tests source checks that a 50 px column wins over a conflicting 175 px first-cell width in a 200 px fixed-layout table. The test credits Microsoft as the author and Gérard Talbot as the reviewer. SHA-256 for the original file is c7d04ee29f0758b6a0b97f8b55df2697fa67088358ba921cc8b64866cd4b35ab. [Pinned WPT source](https://github.com/web-platform-tests/wpt/blob/1beb4dfc5458e59185d814add60107b0a48fdee3/css/CSS2/tables/fixed-table-layout-012.xht)

This adaptation uses the bound table's header for the competing cell width and inline width declarations for both inputs. It checks rendered header and body widths and alignment. Removing the explicit column width tests that the header width still takes effect. This verifies one adapted assertion in the bound-table layout and does not measure static HTML table rendering or the WPT screenshot.

The source fixture remains under the [upstream BSD-3-Clause license](LICENSE.md).
