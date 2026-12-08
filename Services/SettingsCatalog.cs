using System;
using System.Collections.Generic;

namespace NarakaOptimizer.Services;

/// <summary>
/// Catálogo de optimizaciones permitidas. Solo ajustes gráficos, de audio y de motor (boot.config).
/// Se excluyen deliberadamente física de personaje, upscalers/frame generation,
/// Reflex/Anti-Lag, límite de FPS y cualquier parámetro de red: no se busca ventaja competitiva.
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
            Title = "Eliminar sombras",
            Explanation = "Fija el nivel de sombras al mínimo y desactiva las sombras por ray tracing. " +
                          "Reduce el coste de renderizado de sombras sin alterar la visibilidad de los personajes.",
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "m_shadowQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Nivel de sombras al mínimo"
                },
                new()
                {
                    Key = "raytracingShadow",
                    Kind = ActionKind.SetBoolean,
                    BooleanValue = false,
                    Description = "Sombras por ray tracing desactivadas"
                }
            }
        },
        new SettingDefinition
        {
            Id = "low_meshes",
            Title = "Reducir calidad de mallas",
            Explanation = "Fija m_modelQualityLevel y m_tessellationQualityLevel en 0. Reduce la geometría y " +
                          "la teselación de los escenarios y también la distancia de aparición de hierba, " +
                          "escombros y terreno, lo que alivia la carga de CPU y GPU. Tras algunas " +
                          "actualizaciones del juego estos valores pueden volver a 1.",
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "m_modelQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Calidad de mallas al mínimo"
                },
                new()
                {
                    Key = "m_tessellationQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Teselación al mínimo"
                }
            }
        },
        new SettingDefinition
        {
            Id = "low_environment_fx",
            Title = "Reducir AO, nubes y reflexiones",
            Explanation = "Fija m_aoLevel, m_cloudQualityLevel y m_SSRLevel en 0 (Muy bajo). Reduce el coste " +
                          "de la oclusión ambiental, las nubes y las reflexiones SSR; útil cuando el juego " +
                          "restablece estos valores a 1.",
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "m_aoLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Oclusión ambiental al mínimo"
                },
                new()
                {
                    Key = "m_cloudQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Calidad de nubes al mínimo"
                },
                new()
                {
                    Key = "m_SSRLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Reflexiones SSR al mínimo"
                }
            }
        },
        new SettingDefinition
        {
            Id = "low_effects_lighting",
            Title = "Reducir efectos, luz y postproceso",
            Explanation = "Fija m_visualEffectsQualityLevel, m_volumetricLightLevel, m_PostProcessingLevel y " +
                          "m_LightingQualityLevel en 0. Reduce partículas, luz volumétrica, efectos de " +
                          "postproceso e iluminación dinámica para aliviar la carga de CPU y GPU.",
            Role = ConfigRole.Graphics,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "m_visualEffectsQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Efectos visuales al mínimo"
                },
                new()
                {
                    Key = "m_volumetricLightLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Luz volumétrica al mínimo"
                },
                new()
                {
                    Key = "m_PostProcessingLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Postproceso al mínimo"
                },
                new()
                {
                    Key = "m_LightingQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Calidad de iluminación al mínimo"
                }
            }
        },
        new SettingDefinition
        {
            Id = TextureResolutionSettingId,
            Title = "Resolución de personajes y skins",
            Explanation = "Ajusta la resolución de las texturas de personajes y skins. Los valores más " +
                          "bajos reducen el consumo de VRAM y los tiempos de carga de texturas.",
            Role = ConfigRole.Graphics,
            IsOptionalValue = true,
            ValueOptions = new[] { "0 - Mínima", "1 - Baja", "2 - Media", "3 - Alta" },
            DefaultOptionIndex = 0,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "m_textureQualityLevel",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Resolución de texturas de personajes/skins"
                }
            }
        },
        new SettingDefinition
        {
            Id = BootThreadsSettingId,
            Title = "Hilos del motor (boot.config)",
            Explanation = "Limita el número de hilos de trabajo de Unity mediante customized-thread-max. " +
                          "Un valor más bajo reduce la contención de CPU en equipos con muchos núcleos y " +
                          "mejora la estabilidad.",
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { "2 hilos", "4 hilos", "6 hilos", "8 hilos (original)" },
            DefaultOptionIndex = 1,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "customized-thread-max",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 4,
                    Description = "Hilos de trabajo del motor"
                }
            }
        },
        new SettingDefinition
        {
            Id = BootGcSettingId,
            Title = "Recolección de basura (boot.config)",
            Explanation = "Establece el tiempo máximo que el recolector de basura de Unity puede usar por " +
                          "fotograma. Los valores bajos reparten la limpieza de memoria y suavizan los " +
                          "tirones, a costa de un mayor uso de RAM.",
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { "1 ms (más suave)", "2 ms", "3 ms (original)", "5 ms (menos frecuente)" },
            DefaultOptionIndex = 2,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "gc-max-time-slice",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 3,
                    Description = "Tiempo máximo de GC por fotograma"
                }
            }
        },
        new SettingDefinition
        {
            Id = BootGfxJobsSettingId,
            Title = "Trabajos gráficos multi-hilo (boot.config)",
            Explanation = "Activa o desactiva los dos flags de Graphics Jobs del motor. Mantenerlos " +
                          "activados reparte el trabajo de renderizado entre hilos; desactivarlos reduce " +
                          "el paralelismo y permite diagnosticar tirones por contención de CPU con DX12.",
            Role = ConfigRole.BootConfig,
            IsOptionalValue = true,
            ValueOptions = new[] { "Activados (original)", "Solo estándar", "Desactivados (prueba)" },
            DefaultOptionIndex = 0,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "gfx-enable-gfx-jobs",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 1,
                    Description = "Graphics Jobs estándar"
                },
                new()
                {
                    Key = "gfx-enable-native-gfx-jobs",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 1,
                    Description = "Graphics Jobs nativos"
                }
            }
        },
        new SettingDefinition
        {
            Id = AudioQualitySettingId,
            Title = "Bajar calidad del sonido",
            Explanation = "Escala las curvas RTPC de Wwise en AudioPreference.json. Esta versión del juego " +
                          "no expone una frecuencia de muestreo editable, por lo que reduce los niveles de " +
                          "audio en lugar de la tasa de muestreo; también atenúa los avisos direccionales.",
            Role = ConfigRole.Audio,
            IsOptionalValue = true,
            ValueOptions = new[] { "75% del original", "50% del original", "25% del original" },
            DefaultOptionIndex = 1,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "rtpcValue",
                    Kind = ActionKind.ScaleNumbers,
                    ScaleFactor = 0.5,
                    Description = "Curvas RTPC de audio"
                }
            }
        },
        new SettingDefinition
        {
            Id = "no_spatial_audio",
            Title = "Desactivar sonido espacial integrado",
            Explanation = "Cambia la regla de paneo de Wwise/Unity de binaural a estéreo. Elimina el " +
                          "procesamiento espacial integrado sin silenciar el juego.",
            Role = ConfigRole.Audio,
            Actions = new List<SettingAction>
            {
                new()
                {
                    Key = "panningRule",
                    Kind = ActionKind.SetInteger,
                    IntegerValue = 0,
                    Description = "Paneo estéreo (sin espacialización integrada)"
                }
            }
        }
    };

    public static string LayoutName(GameLayout layout) => layout switch
    {
        GameLayout.Steam => "Steam (Unity / QualitySettingsData.txt)",
        GameLayout.Epic => "Epic Games (Unity / QualitySettingsData.txt)",
        GameLayout.XboxMsix => "Xbox / Microsoft Store (MSIX, carpeta Content)",
        GameLayout.Custom => "Instalación personalizada",
        _ => "No reconocida"
    };
}
