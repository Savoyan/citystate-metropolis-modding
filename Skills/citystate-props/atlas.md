# Prop_0 atlas map

A rough guide to the vanilla Prop_0 atlas, to find a material quickly. The exported `Prop_0_albedo.png` (Export template) is the truth: open it, and check a region at full size before mapping onto it. A `propatlas` mod may change what each cell shows.

**Cells**: 8 x 8, written `column,row`, column 0-7 from the left, row 0-7 from the **top** of the picture. In Blender's UV editor (V up), cell `c,r` covers U from c/8 to (c+1)/8 and V from 1 - (r+1)/8 to 1 - r/8. Example: cell 7,5 covers U 0.875-1.0, V 0.25-0.375.

Cut-out = the alpha cuts the shape out (fences, leaves, laundry).

| Row | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| **0** | painted wood boards, blue-grey, weathered (wood, not metal) | ochre wood planks | brown wood slats | red-brown wood planks | soil | terracotta roof tiles | rusty corrugated sheet | glass panes in dark frames |
| **1** | white corrugated cladding | dark grey standing seam | grey plate with rust streaks and a riveted seam band; white panels with door and stickers | two fan grilles; weathered white panels | faded red riveted panel and louvre band; coil grille | sand-coloured plaster; condenser tops (grilles, fan) | solar cells; tank shell with welds and stencils | galvanised closet panels; bronze kiosk front with louvres and door |
| **2** | galvanised duct, chrome, plain black plastic | green and blue bins with labels | wood pallet slats, grating panel, dark perforated plate | white and grey round lids, blue scratched plates | perforated brown plate, rusty plates, rusty tread plate, container side | shipping container sides | shipping container sides | banded drum side and lid, red ribbed panel, red DANGER panel |
| **3** | condenser with fan, white panels | white AC unit front | grey double-door cabinet | grey bolted plate, grey hinged door | galvanised riveted plates | black plastic: TRASH BAG only | dark grey rubber or asphalt | cardboard boxes |
| **4** | gravel, rubble and litter | wooden crates and plank stacks | blue plastic and printed fabric | dark plate, carved wood, sculpted plaster, coloured plastic crates | machine and kiosk fronts; brick course over a stone base | concrete with stains running from the top | concrete blocks; old concrete with moss at its foot | neutral concrete |
| **5** | dark metal trim sheet (scratched plate, jointed panels, ribs, drips) | light metal trim sheet (same bands) | stone cornice and moulding bands | stone paving | cushions and sofas from above, ornament, machine parts | wrecked car from above | manhole covers, drain, crack | rusty plate; concrete strip; steel strips (with 7,6) |
| **6** | debris, rags, leaf piles (cut-out) | laundry on lines (cut-out) | cable bundles on hangers; colour strips with chipped edges (grey, orange, yellow) | pipe photos (silver, red, blue); colour strips | barrier stripes, orange plastic, drink can and sticker | pool water | young tree branch (cut-out) | steel strips (with 7,5); palm and fern leaves (cut-out) |
| **7** | wire mesh fence, 2 x 2 m panel, stiffener every 0.68 m (cut-out) | white picket fence (cut-out) | iron railing bars (cut-out) | empty (fully transparent) | hedge leaves | hedge leaves | flowers and grasses (cut-out) | plants and flowers (cut-out) |

## Useful facts

- Tiling surfaces (claddings, plates, concrete) tile along the picture's width; their top and bottom edges are seams that belong on the edges of a course, panel or wall top. Vanilla props map a cladding cell over about 4.6 m, concrete cells over about 3.5 m, the framed grating panel (2,2) over about 1 x 1 m.
- The steel strips of cells 7,5-7,6 are the plain steel for rails, posts, ladders and thin columns: one long strip per member, in one piece. They do not tile along their length (mirror a repeat if you must).
- The colour strips (2,6 and 3,6, bottom) are painted bands with chipped edges for accents: pick the strip whose width matches the face.
- The pipe photos (3,6, top) have their roundness baked in: put one strip on each face of a thin square tube.
- The metal trim sheets (0,5 and 1,5) are horizontal bands, each with its own seams top and bottom: one band per course or panel.
