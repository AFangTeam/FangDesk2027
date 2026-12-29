# Restyle a built-in widget

Keep the viewer’s timer, current task, wish counters and calendar controls. No recompilation or HTML needed. For ordinary setup see [AGENT_START.md](AGENT_START.md). Start from [Tailored.json](../Example/Tailored.json). A `tone` of `auto` follows the readable wallpaper. `coast`, `sunrise` or `night` seeds one palette on a fresh draft. Use [Theme.json](../Example/Theme.json) for per-control detail.

## Change one thing

Suppose the viewer asks for a soft green calendar on the left with a small moon. Save this as `draft/Theme.json`, merging into any existing widgets. Never replace the viewer’s whole theme to change one card.

```json
{
  "version": 1,
  "widgets": {
    "calendar": {
      "paper": ["#F2F9F4", "#B9DDD5"],
      "ink": "#173D39", "accent": "#226C60",
      "pattern": "orbit", "symbol": "moon.fill",
      "size": "2x1", "side": "left"
    }
  }
}
```

Use [layout controls](LAYOUT.md) when only moving a card. Initial styling needs no second design approval. File moves and system wallpaper changes require local review. An explicit later appearance edit shows a reversible preview.

1. **Initial setup** — write in the prepared draft before `fd validate draft` and install. Do not fetch separate design packages.
2. **Already running** — `fd export-style revision` writes the accepted style and any referenced images to a new local directory. Keep the images private. Edit that copy, then run `fd validate-style revision` and `fd style revision`. These commands use the `fd` shorthand in the setup guide.
3. **While previewing** — edit the same directory and repeat validation and `fd style`. Exporting again would start from the accepted version. Look for `status=preview` and the requested theme ID in `fd status`. On another Space, return to the selected desktop. Show this one live preview. The viewer may keep, roll back or ask for one more adjustment. Let the viewer make the final choice.
4. **After accepting** — verify `ready`, `styledWidgets`, `omitted`, readability and the real interaction. The menu command **切回上次的外观与排版** swaps the last appearance and layout. Data such as counter increments and task edits survives. A new profile, HTML change or physical move has its own history.

## Fields

| Key | Permitted footprint | What stays functional |
|---|---|---|
| `calendar` | `1x1` or `2x1` | Month navigation |
| `hour` | `2x1` | Local task editor and today’s Calendar picker |
| `year` | `4x4` | Year or life progress |
| `wishes` | `1x1` or `2x1` | Annual goals, count and undo |
| `photo` | All three | Up to five local images, paging, replacement and undo |
| `resume`, `rest`, `water` | `1x1` or `2x1` | Last note, short break, water log |
| `palette`, `habit`, `milestone` | `1x1` or `2x1` | Copy a color, check today, count days |

- Sizes are 164 × 164, 344 × 164 and 344 × 344 points. Use `side` of `auto`, `left` or `right`. Pins, available room and the central object take priority. Only enabled cards are shown. Keep text away from strong photo details.
- All fields are optional. `paper` is a pair of `#RRGGBB` colors. `ink` and `accent` are individual colors. The renderer can increase contrast. `pattern` accepts `plain`, `waves`, `ridges`, `orbit` or `stars`. Choose a system `symbol` available on the viewer’s Mac. The album displays photography and uses the accent for its page indicator. Use patterns and symbols on the other cards.
- `images` takes a list of up to five filenames on the album, one elsewhere. `crop` is a horizontal and vertical fraction between 0 and 1. Default `[0.5,0.5]`. `opacity` is image strength from 0 to 1. Manual replacements take precedence over theme photos, then the photos the viewer individually approved in the local desktop review. Leave `photo.images` unset unless the viewer supplied specific pictures. An empty album gives its space to a [useful tool](TOOLKIT.md).
- Put only referenced photos in `Backgrounds/` beside `Theme.json`. Each must be a real local image, at most 12 MiB, 48 MP and 16,000 px per side. Use 1–64 ASCII letters, digits, hyphens or underscores followed by `.jpg`, `.jpeg`, `.heic`, `.png` or `.webp`. No URLs, links, subpaths or other files. Only use images the viewer explicitly chooses. Copies may include metadata. Do not upload or publish the draft.
- Top-level `motif` controls the interactive detail on the wallpaper. Merge it next to `version` and `widgets`. Use `auto`, a live choice or your own [skyLines](SKY.md) with `ink` or `trace`. Example `{"version":1,"widgets":{},"motif":"trace","skyLines":[[[4,65],[29,40],[51,52],[78,18],[97,30]]]}`. The host chooses placement and contrast. Use `fd sky NAME` for a single switch. A theme changes appearance while the plan owns the click.
- Theme files have a 64 KiB limit. They cannot run code or grant access. New tools, folder rules and the primary click belong in the [design plan](AUTHORING.md). Built-in presets are also available by right-clicking a card.

### When an adapted desktop still looks like the mountain preset

Check the actual profile, wallpaper and overrides separately. A fresh full adaptation uses
`mode:"create"`, `wallpaper:"keep"` and `tone:"auto"`. A chapter extension preserves
the accepted Theme.json. Setting auto alone does not clear its explicit colors. Never reset
the whole profile or the file journal to change the appearance.

For an existing profile, export the accepted style into a new private directory as above.
If the viewer wants the affected cards to follow the wallpaper again, remove only their
unwanted `paper`, `ink` and `accent` fields. Keep size, side, images, crop, controls and
state. Use `pattern:"plain"` to suppress mountain decoration if requested. With a known
color preference and an unreadable picture, set the desired colors directly on those cards.
Validate and preview. Leave acceptance to the viewer. Check `analysis` and `styledWidgets`.
Builds reporting `widgetPaletteSource` and `widgetColorOverrides` also distinguish the
base palette from per-card color overrides. A fallback is not a sampled wallpaper.

### Keep the original sun when a system picture cannot be verified

On Mac, check the system wallpaper receipt independently of the interaction. A mountain
choice can leave the current wallpaper in place if its backup fails or the viewer later
changes it. In builds reporting `requestedWallpaper`, `wallpaper` and `nativeDesktop.wallpaper`,
compare the original request with the effective picture and the system result. A retained
request can keep the focus sun on a clear surface. Faces, competing bright sources, busy
crops and obstructions still take priority. Explicit custom motifs and deliberate current
wallpaper choices keep their own rules. Check `motif`, `elementVisible` and `clockCentered`.

Use the menu bar to retry the mountain after review or reveal the bundled original if
offered. After a manual wallpaper change use the menu to match the current picture again.
Use the existing widget checklist to change tools without running folder setup.
