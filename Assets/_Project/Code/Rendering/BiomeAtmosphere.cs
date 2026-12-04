using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deeploration.Rendering
{
    /// <summary>
    /// Override di Volume per l'atmosfera di un bioma: colore e densità della nebbia, luce ambiente.
    /// Non lo disegna una render feature: lo legge BiomeAtmosphereDriver e lo scrive su RenderSettings.
    /// I default sono la nebbia blu notte della scena di gioco.
    /// </summary>
    [Serializable]
    [VolumeComponentMenu("Deeplonauts/Biome Atmosphere")]
    public sealed class BiomeAtmosphere : VolumeComponent
    {
        [Tooltip("Colore della nebbia e dello sfondo della camera.")]
        public ColorParameter fogColor = new(new Color(0f, 0.057f, 0.113f), false, false, true);

        [Tooltip("Densità della nebbia ExponentialSquared.")]
        public ClampedFloatParameter fogDensity = new(0.065f, 0f, 0.3f);

        [Tooltip("Luce ambiente piatta (RenderSettings.ambientLight).")]
        public ColorParameter ambientColor = new(new Color(0.005f, 0.01f, 0.018f), false, false, true);

        [Tooltip("Tinta della neve marina, moltiplica il colore del suo materiale (alpha compresa).")]
        public ColorParameter snowTint = new(Color.white, false, true, true);

        [Tooltip("Quantità di neve marina: moltiplica emissione e numero massimo di particelle.")]
        public ClampedFloatParameter snowAmount = new(1f, 0f, 4f);

        [Tooltip("Velocità della neve marina (simulation speed del sistema).")]
        public ClampedFloatParameter snowSpeed = new(1f, 0.1f, 3f);
    }
}
