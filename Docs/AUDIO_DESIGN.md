# Audio de Exhibition Edition

La pista original `Exhibition/FinalCombatMenu.wav` es un bucle estéreo de 40 segundos con sintetizadores graves, pulsos electrónicos, motivo melódico y percusión profunda. Industrial conserva su motor y ecos metálicos. `Tools/Exhibition/generate_audio.py` regenera el ambiente industrial.

El AudioSource persistente de interfaz conserva su posición durante los cambios de pantalla. Al entrar en combate se atenúa y pausa. El ambiente del mapa entra gradualmente. Los sonidos y grupos de AudioMixer disponibles de la integración anterior se conservan. En combate se mantienen disparos y movimiento espaciales. Las opciones de volumen persisten por instalación. El sistema audiovisual nuevo requiere evaluación auditiva y visual en Unity.

## Nivel de mezcla

| WAV PCM original | Pico | RMS |
| --- | --- | --- |
| Menu de Exhibition | −11.05 dBFS | −24.70 dBFS |
| FinalCombatMenu | −1.72 dBFS | −16.32 dBFS |

El AudioSource anterior aplicaba el control de música por 0.62, una atenuación adicional de aproximadamente 4.15 dB al máximo. El snapshot de Music del mixer heredado no tenía una reducción de ganancia configurada en sus valores guardados. La pista nueva usa un AudioSource 2D con el control lineal de música y el volumen maestro del AudioListener. Los demás controles mantienen sus rutas. El AudioSource persistente reanuda la pista tras el combate y el ambiente industrial se conserva durante la partida. Los valores de la tabla se midieron en los WAV. La escucha y la mezcla conjunta con los efectos quedan por verificar en Unity.

## Arsenal de v1.2.0

Los disparos usan Gun.wav, MachineGun2.wav y Shotgun.wav de los prefabs originales. El canal Effects recibe los disparos locales 2D y remotos 3D desde fuentes dedicadas. Diagnose Weapon Audio consulta el mismo catálogo de la partida. [Referencias y pruebas](STABLE_EXHIBITION_V120.md)
