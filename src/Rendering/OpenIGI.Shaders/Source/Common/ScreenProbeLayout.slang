// Keep the sample near its tile centre. Crossing the full tile every trace
// resampled even a stationary history by almost a cell, diffusing it across
// edges. Four central pixels still cover both sides of a thin silhouette.
int2 ProbeTileOffset(int frame, int step)
{
    int2 phase = int2(frame & 1, (frame >> 1) & 1);
    return max(int2(0, 0), int2(step / 2, step / 2) - phase);
}
