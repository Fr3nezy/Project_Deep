// FinFlutter: secondary motion of flat fin membranes in the vertex shader, after skinning.
// Mask: vertex colour R (0 where the fin meets the body, 1 on the free edge), painted or baked in Blender.
// The wave runs along object Z from the head (+Z) toward the tail, displacing along the vertex normal:
// fins are single planes, so the normal is the only sideways direction they have.
// Needs in UnityPerMaterial: _FinAmplitude (m at the edge, 0 = off), _FinWavelength (m), _FinPhase (rad),
// _FinAmount (0..1). Phase and amount are integrated in C# (Leviathan) and set through a MaterialPropertyBlock,
// so a change of speed never makes the phase jump.
#ifndef DEEPLONAUTS_FIN_FLUTTER_INCLUDED
#define DEEPLONAUTS_FIN_FLUTTER_INCLUDED

void FinFlutter(float mask, inout float3 positionOS, inout float3 normalOS)
{
    float amplitude = _FinAmplitude * _FinAmount * mask * mask;
    if (amplitude <= 0.0) return;

    float k = 6.2831853 / max(_FinWavelength, 1e-3);
    float arg = _FinPhase + positionOS.z * k;
    float3 n = normalize(normalOS);
    positionOS += n * (amplitude * sin(arg));
    // Tilt the normal by the slope of the wave along Z, so the light shows the ripple on a flat plane.
    // The mask gradient is left out: it only matters near the root, where the amplitude is small.
    normalOS = normalize(n - float3(0, 0, amplitude * k * cos(arg)));
}

#endif
