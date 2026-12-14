# Version history

## 0.5.5 · Window behavior and multi-monitor layouts

- Closed groups sit behind application windows. Hold the center or choose **Edit** to bring the entire group to the front. Closing the group returns it to the desktop.
- The per-group **Always on top** option has been removed. Previously pinned groups follow the new behavior automatically.
- RingPocket now saves a monitor identifier alongside each group's position so it can find the same display if Windows changes the monitor numbers.

## 0.5.4 · Snap group centers to the desktop grid

- Enable **Snap group centers to the desktop icon grid** in Settings to align a newly created group or a group dropped with Ctrl. Placement uses the destination monitor and skips occupied cells. Existing groups keep their positions until moved.

## 0.5.3 · Six shortcuts on one orbit

- Adding a sixth shortcut to an unobstructed Orbit group places all six on one regular hexagon, with two icons at the top and two at the bottom. Near the edge of a screen, the launcher can still open inward.

## 0.5.2 · Multi-monitor menu fix

- Group and tray submenus stay on the monitor where you opened the menu, including when a group sits near a shared screen edge.
- Adjacent menus meet at the selected row so you can move the pointer into **Settings → Language** without crossing an empty gap.

## 0.5.1 · Seven interface languages

- Choose English, Russian, Spanish, Brazilian Portuguese, German, Simplified Chinese or Japanese on the first screen of Setup. English is preselected. RingPocket starts in the chosen language.
- Switch languages immediately from Settings in a group or the notification area. Existing group names and shortcuts are preserved.
- The installer and portable ZIP include user guides in all seven languages.

## 0.5.0 · First public release

- Standalone Windows 11 x64 project with a per-user installer, portable download, source build, desktop integration tests and checksums.
- Named radial groups, multiple monitors, three visual styles, group icons and paged shortcut layouts.
- Optional move from the personal desktop. Returning a shortcut preserves its launch details and positions the icon near the drop point. The drag preview follows the pointer outside the orbit.
- Project history is available in the SQLite database at the repository root.

## 0.4.5 · RingPocket prototypes

Adopted the Graphite Violet RP identity. Added verified import and return of Windows and internet shortcuts, collision handling, Explorer placement, sharper artwork, ordinary-user launch through Explorer, and a drag preview with cancellation.

## 0.4.0 · Multi-monitor packaging

Added group creation and movement across monitors and a per-user installer for the earlier Orbit build.

## 0.3.0 · Appearance and editing

Introduced the Graphite, Petals and Orbit layouts, animated expansion, dark menus, group names and directional captions. Added drag reordering and optimized shortcut edits.

## 0.2.0 · Editable groups

Added multiple persistent groups, drag-in import, edit mode, tray controls, group-specific icons and desktop integration.

## 0.1.0 · Gesture prototype

Introduced the press, point and release gesture for launching shortcuts from a radial group.
