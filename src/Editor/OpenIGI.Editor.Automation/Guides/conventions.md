# Editor conventions

Start with `editor_status`. Check the title, mission, selection and unsaved changes before opening another mission. Save work you intend to keep with `mission_save` before switching.

Use metres for positions. Z points up. For tools that take a heading in degrees, 0 faces north and 90 faces west. Check the tool's schema before supplying a height or angle.

Give each object a name that describes its location and role, such as `north_gate_switch`. Keep the IDs returned by the editor for later references. Check the available models before placing props.

Make one related group of changes at a time. Inspect the result, use `undo` if needed and run `mission_validate` after repairs. Play through the changed area before saving the final version.
