#ifndef OPENIGI_PANE_OPTICS
#define OPENIGI_PANE_OPTICS

// Both passes see the same two air/glass interfaces. The refracted cosine
// also sets the optical path through the film in the transmission pass.
float PaneCosine(float cosine)
{
    return sqrt(1.0 - (1.0 - cosine * cosine) / (1.52 * 1.52));
}

float3 PaneReflectance(float cosine)
{
    float c = saturate(cosine);
    float t = PaneCosine(c);
    float rs = (c - 1.52 * t) / (c + 1.52 * t);
    float rp = (1.52 * c - t) / (1.52 * c + t);
    // Sum internal returns for each polarisation before averaging.
    float sheet = rs * rs / (1.0 + rs * rs) + rp * rp / (1.0 + rp * rp);

    // Mild cool solar coating. It takes its share from transmitted light
    // and fades to a neutral mirror at grazing incidence.
    float3 film = float3(0.052, 0.077, 0.095) * (1.0 + 0.85 * (1.0 - c));
    return sheet + (1.0 - sheet) * film;
}
#endif
