using System;
using System.Collections.Generic;

namespace NarakaOptimizer.Services;

/// <summary>
/// Catalog of allowed optimizations. Graphics, audio and engine (boot.config) only.
/// Character physics, upscalers/frame generation, Reflex/Anti-Lag, FPS limit and any network
/// parameter are intentionally excluded: no competitive advantage.
/// </summary>
internal static class SettingsCatalog
{
    public const string TextureResolutionSettingId = "character_skin_res";
    public const string AudioQualitySettingId = "low_audio";
    public const string BootThreadsSettingId = "boot_threads";
    public const string BootGcSettingId = "boot_gc";
    public const string BootGfxJobsSettingId = "boot_gfx_jobs";

    public static List<SettingDefinition> GetAll() => new()
    {
        new SettingDefinition
        {
            Id = "no_shadows",
            Title = I18n.T("Eliminar sombras", "Disable shadows"),
            Explanation = I18n.T(
                "Fija el nivel de sombras al mínimo y desactiva las sombras por ray tracing. Reduce el coste de renderizado de sombras sin alterar la visibilidad de los personajes.",
                "Sets shadow level to minimum and disables ray-traced shadows. Reduces shadow rendering cost without changing character visibility."),
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new() { Key = "m_shadowQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Nivel de sombras al mínimo", "Shadow level at minimum") },
                new() { Key = "raytracingShadow", Kind = ActionKind.SetBoolean, BooleanValue = false, Description = I18n.T("Sombras por ray tracing desactivadas", "Ray-traced shadows disabled") }
            }
        },
        new SettingDefinition
        {
            Id = "low_meshes",
            Title = I18n.T("Reducir calidad de mallas", "Reduce mesh quality"),
            Explanation = I18n.T(
                "Fija m_modelQualityLevel y m_tessellationQualityLevel en 0. Reduce la geometría y la teselación de los escenarios y también la distancia de aparición de hierba, escombros y terreno, lo que alivia la carga de CPU y GPU. Tras algunas actualizaciones del juego estos valores pueden volver a 1.",
                "Sets m_modelQualityLevel and m_tessellationQualityLevel to 0. Reduces scene geometry and tessellation and also the draw distance of grass, debris and terrain, lowering CPU/GPU load. Some game updates may reset these values to 1."),
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new() { Key = "m_modelQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Calidad de mallas al mínimo", "Mesh quality at minimum") },
                new() { Key = "m_tessellationQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Teselación al mínimo", "Tessellation at minimum") }
            }
        },
        new SettingDefinition
        {
            Id = "low_environment_fx",
            Title = I18n.T("Reducir AO, nubes y reflexiones", "Reduce AO, clouds and reflections"),
            Explanation = I18n.T(
                "Fija m_aoLevel, m_cloudQualityLevel y m_SSRLevel en 0 (Muy bajo). Reduce el coste de la oclusión ambiental, las nubes y las reflexiones SSR; útil cuando el juego restablece estos valores a 1.",
                "Sets m_aoLevel, m_cloudQualityLevel and m_SSRLevel to 0 (Very low). Reduces the cost of ambient occlusion, clouds and SSR reflections; useful when the game resets these values to 1."),
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new() { Key = "m_aoLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Oclusión ambiental al mínimo", "Ambient occlusion at minimum") },
                new() { Key = "m_cloudQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Calidad de nubes al mínimo", "Cloud quality at minimum") },
                new() { Key = "m_SSRLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Reflexiones SSR al mínimo", "SSR reflections at minimum") }
            }
        },
        new SettingDefinition
        {
            Id = "low_effects_lighting",
            Title = I18n.T("Reducir efectos, luz y postproceso", "Reduce effects, lighting and post-processing"),
            Explanation = I18n.T(
                "Fija m_visualEffectsQualityLevel, m_volumetricLightLevel, m_PostProcessingLevel y m_LightingQualityLevel en 0. Reduce partículas, luz volumétrica, efectos de postproceso e iluminación dinámica para aliviar la carga de CPU y GPU.",
                "Sets m_visualEffectsQualityLevel, m_volumetricLightLevel, m_PostProcessingLevel and m_LightingQualityLevel to 0. Reduces particles, volumetric light, post-processing effects and dynamic lighting to lower CPU/GPU load."),
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new() { Key = "m_visualEffectsQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Efectos visuales al mínimo", "Visual effects at minimum") },
                new() { Key = "m_volumetricLightLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Luz volumétrica al mínimo", "Volumetric light at minimum") },
                new() { Key = "m_PostProcessingLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Postproceso al mínimo", "Post-processing at minimum") },
                new() { Key = "m_LightingQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Calidad de iluminación al mínimo", "Lighting quality at minimum") }
            }
        },
        new SettingDefinition
        {
            Id = TextureResolutionSettingId,
            Title = I18n.T("Resolución de personajes y skins", "Character and skin texture resolution"),
            Explanation = I18n.T(
                "Ajusta la resolución de las texturas de personajes y skins. Los valores más bajos reducen el consumo de VRAM y los tiempos de carga de texturas.",
                "Adjusts the resolution of character and skin textures. Lower values reduce VRAM usage and texture loading time."),
            Role = ConfigRole.Graphics,
            IsOptionalValue = true,
            ValueOptions = new[] { I18n.T("0 - Mínima", "0 - Minimum"), I18n.T("1 - Baja", "1 - Low"), I18n.T("2 - Media", "2 - Medium"), I18n.T("3 - Alta", "3 - High") },
            DefaultOptionIndex = 0,
            Actions = new List<SettingAction>
            {
                new() { Key = "m_textureQualityLevel", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Resolución de texturas de personajes/skins", "Character/skin texture resolution") }
            }
        },
        new SettingDefinition
        {
            Id = BootThreadsSettingId,
            Title = I18n.T("Hilos del motor (boot.config)", "Engine worker threads (boot.config)"),
            Explanation = I18n.T(
                "Limita el número de hilos de trabajo de Unity mediante customized-thread-max. Un valor más bajo reduce la contención de CPU en equipos con muchos núcleos y mejora la estabilidad.",
                "Limits Unity worker threads via customized-thread-max. A lower value reduces CPU contention on many-core systems and can improve stability."),
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { I18n.T("2 hilos", "2 threads"), I18n.T("4 hilos", "4 threads"), I18n.T("6 hilos", "6 threads"), I18n.T("8 hilos (original)", "8 threads (original)") },
            DefaultOptionIndex = 1,
            Actions = new List<SettingAction>
            {
                new() { Key = "customized-thread-max", Kind = ActionKind.SetInteger, IntegerValue = 4, Description = I18n.T("Hilos de trabajo del motor", "Engine worker threads") }
            }
        },
        new SettingDefinition
        {
            Id = BootGcSettingId,
            Title = I18n.T("Recolección de basura (boot.config)", "Garbage collection (boot.config)"),
            Explanation = I18n.T(
                "Establece el tiempo máximo que el recolector de basura de Unity puede usar por fotograma. Los valores bajos reparten la limpieza de memoria y suavizan los tirones, a costa de un mayor uso de RAM.",
                "Sets the maximum time Unity's garbage collector may use per frame. Lower values spread memory cleanup and smooth stutters, at the cost of higher RAM usage."),
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { I18n.T("1 ms (más suave)", "1 ms (smoother)"), "2 ms", I18n.T("3 ms (original)", "3 ms (original)"), I18n.T("5 ms (menos frecuente)", "5 ms (less frequent)") },
            DefaultOptionIndex = 2,
            Actions = new List<SettingAction>
            {
                new() { Key = "gc-max-time-slice", Kind = ActionKind.SetInteger, IntegerValue = 3, Description = I18n.T("Tiempo máximo de GC por fotograma", "Max GC time per frame") }
            }
        },
        new SettingDefinition
        {
            Id = BootGfxJobsSettingId,
            Title = I18n.T("Trabajos gráficos multi-hilo (boot.config)", "Multi-threaded graphics jobs (boot.config)"),
            Explanation = I18n.T(
                "Activa o desactiva los dos flags de Graphics Jobs del motor. Mantenerlos activados reparte el trabajo de renderizado entre hilos; desactivarlos reduce el paralelismo y permite diagnosticar tirones por contención de CPU con DX12.",
                "Enables or disables the engine's two Graphics Jobs flags. Keeping them enabled spreads rendering work across threads; disabling them reduces parallelism and can help diagnose CPU-contention stutters with DX12."),
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { I18n.T("Activados (original)", "Enabled (original)"), I18n.T("Solo estándar", "Standard only"), I18n.T("Desactivados (prueba)", "Disabled (test)") },
            DefaultOptionIndex = 0,
            Actions = new List<SettingAction>
            {
                new() { Key = "gfx-enable-gfx-jobs", Kind = ActionKind.SetInteger, IntegerValue = 1, Description = I18n.T("Graphics Jobs estándar", "Standard Graphics Jobs") },
                new() { Key = "gfx-enable-native-gfx-jobs", Kind = ActionKind.SetInteger, IntegerValue = 1, Description = I18n.T("Graphics Jobs nativos", "Native Graphics Jobs") }
            }
        },
        new SettingDefinition
        {
            Id = AudioQualitySettingId,
            Title = I18n.T("Bajar calidad del sonido", "Lower sound quality"),
            Explanation = I18n.T(
                "Escala las curvas RTPC de Wwise en AudioPreference.json. Esta versión del juego no expone una frecuencia de muestreo editable, por lo que reduce los niveles de audio en lugar de la tasa de muestreo; también atenúa los avisos direccionales.",
                "Scales Wwise RTPC curves in AudioPreference.json. This game version does not expose an editable sample rate, so it reduces audio levels instead of sample rate; it also attenuates directional cues."),
            Role = ConfigRole.Audio,
            IsOptionalValue = true,
            ValueOptions = new[] { I18n.T("75% del original", "75% of original"), I18n.T("50% del original", "50% of original"), I18n.T("25% del original", "25% of original") },
            DefaultOptionIndex = 1,
            Actions = new List<SettingAction>
            {
                new() { Key = "rtpcValue", Kind = ActionKind.ScaleNumbers, ScaleFactor = 0.5, Description = I18n.T("Curvas RTPC de audio", "Audio RTPC curves") }
            }
        },
        new SettingDefinition
        {
            Id = "no_spatial_audio",
            Title = I18n.T("Desactivar sonido espacial integrado", "Disable built-in spatial audio"),
            Explanation = I18n.T(
                "Cambia la regla de paneo de Wwise/Unity de binaural a estéreo. Elimina el procesamiento espacial integrado sin silenciar el juego.",
                "Switches Wwise/Unity panning rule from binaural to stereo. Removes built-in spatial processing without muting the game."),
            Role = ConfigRole.Audio,
            Actions = new List<SettingAction>
            {
                new() { Key = "panningRule", Kind = ActionKind.SetInteger, IntegerValue = 0, Description = I18n.T("Paneo estéreo (sin espacialización integrada)", "Stereo panning (no built-in spatialization)") }
            }
        }
    };

    public static string LayoutName(GameLayout layout) => layout switch
    {
        GameLayout.Steam => I18n.T("Steam (Unity / QualitySettingsData.txt)", "Steam (Unity / QualitySettingsData.txt)"),
        GameLayout.Epic => I18n.T("Epic Games (Unity / QualitySettingsData.txt)", "Epic Games (Unity / QualitySettingsData.txt)"),
        GameLayout.XboxMsix => I18n.T("Xbox / Microsoft Store (MSIX, carpeta Content)", "Xbox / Microsoft Store (MSIX, Content folder)"),
        GameLayout.Custom => I18n.T("Instalación personalizada", "Custom installation"),
        _ => I18n.T("No reconocida", "Unrecognized")
    };

    public static string RoleName(ConfigRole role) => role switch
    {
        ConfigRole.Graphics => I18n.T("Gráficos", "Graphics"),
        ConfigRole.Audio => I18n.T("Audio", "Audio"),
        ConfigRole.BootConfig => I18n.T("Motor (boot.config)", "Engine (boot.config)"),
        _ => I18n.T("Launcher (solo lectura)", "Launcher (read-only)")
    };
}
