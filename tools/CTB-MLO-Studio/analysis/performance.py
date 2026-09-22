from __future__ import annotations


def score_room(room) -> tuple[int, str]:
    """Return a transparent heuristic score, not a GTA engine hard limit."""
    score = 0

    if room.triangle_count >= 500_000:
        score += 3
    elif room.triangle_count >= 250_000:
        score += 2
    elif room.triangle_count >= 100_000:
        score += 1

    if room.material_slot_count >= 250:
        score += 3
    elif room.material_slot_count >= 120:
        score += 2
    elif room.material_slot_count >= 60:
        score += 1

    texture_mb = room.estimated_texture_mb
    if texture_mb >= 1024:
        score += 3
    elif texture_mb >= 512:
        score += 2
    elif texture_mb >= 256:
        score += 1

    if room.overlapping_light_count >= 40:
        score += 3
    elif room.overlapping_light_count >= 20:
        score += 2
    elif room.overlapping_light_count >= 10:
        score += 1

    if room.large_texture_count >= 20:
        score += 2
    elif room.large_texture_count >= 8:
        score += 1

    if score >= 9:
        risk = "CRITICAL"
    elif score >= 6:
        risk = "HIGH"
    elif score >= 3:
        risk = "MEDIUM"
    else:
        risk = "LOW"
    return score, risk


def build_recommendation(room) -> str:
    recommendations = []
    if room.triangle_count >= 250_000:
        recommendations.append("split heavy props or shell groups into smaller YDR units")
    if room.material_slot_count >= 120:
        recommendations.append("merge compatible materials to reduce draw-call pressure")
    if room.estimated_texture_mb >= 512:
        recommendations.append("audit large and duplicate textures before creating YTD groups")
    if room.large_texture_count >= 8:
        recommendations.append("review 4K+ textures and downscale assets that do not need them")
    if room.overlapping_light_count >= 20:
        recommendations.append("shorten light cutoff ranges that cross into this room")
    if room.shared_texture_count > room.exclusive_texture_count * 2 and room.texture_count:
        recommendations.append("keep heavily shared textures in a shared YTD")

    if not recommendations:
        return "No strong split signal from the current heuristic profile."
    text = "; ".join(recommendations)
    return text[:1].upper() + text[1:] + "."
