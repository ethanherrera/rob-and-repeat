"""Give divided storage a control per pull without renumbering other fixtures."""


def separate_compartments(actions, handles):
    # Job gates and stock refer to existing action indices. Leave the first
    # compartment in place and append the rest after every original action.
    extra = []
    for action in actions:
        parts = action['parts']
        if len(parts) == 1:
            continue
        points = handles(parts)
        if points is None:
            continue
        assert len(points) == len(parts) and action['kind'] in ('drawer', 'lid')
        action.update(at=points[0], parts=parts[:1])
        for part, point in zip(parts[1:], points[1:]):
            single = dict(action, at=point, parts=[part])
            single.pop('inspection', None)
            extra.append(single)
    actions.extend(extra)
