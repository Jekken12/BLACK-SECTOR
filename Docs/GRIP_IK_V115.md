# BLACK SECTOR · Grip & IK Correction v1.1.5

## Diagnóstico

El rig exportado usa el Avatar de `Gun_Mesh.FBX` y los controladores de primera persona de pistola, rifle y escopeta. Sus clips Idle, equipamiento, disparo y recarga llevan curvas propias de brazos y arma. `WeaponHandle` cuelga de la palma derecha. Los clips originales mantienen juntos la mano y el arma desde la autoría, y sus controladores tienen el pase de IK desactivado.

El prefab tiene las cadenas `Character001[R/L]Arm1 → Arm21 → Arm22 → ArmPalm`. Los tramos de brazo y antebrazo miden aproximadamente 0,275 m y 0,316 m. `Arm22` permite repartir el giro del antebrazo. Cada mano tiene cinco dedos con tres articulaciones. El eje local −X recorre las falanges. La normal del dorso se reconstruye con la línea muñeca–nudillos y el sentido índice–meñique, que se refleja entre las manos.

En v1.1.4 el montaje externo recibía la rotación de una palma del rifle, con una rotación adicional en el caso del cuchillo. El brazo se resolvía desde referencias de reposo distintas y, al final, se imponía la rotación de muñeca. Una posición alcanzable podía quedar combinada con una orientación incompatible. La comprobación matemática de una primera iteración de v1.1.5 también encontró correcciones de giro cercanas a ±180° al iniciar el antebrazo desde el plano del codo.

## Sistema visual

El proyecto no tiene Unity Animation Rigging instalado. Se usa un IK analítico de dos huesos sobre el rig original. Lo ejecuta `AnimatedRig.LateUpdate` después del Animator. La solución calcula el codo dentro del alcance real de la cadena y usa el hint junto con la dirección anatómica del agarre. Transporta la relación de reposo entre la palma y el antebrazo hasta el agarre, y reparte una corrección continua entre `Arm21` y `Arm22`. Al volver a un arma original, restaura las transformaciones locales de los huesos manipulados.

Los perfiles tienen `RightHandGrip`, `LeftHandGrip`, `RightElbowHint` y `LeftElbowHint`. El agarre representa el contacto de la palma. El offset anatómico de la palma sitúa la muñeca a partir de ese contacto. Cada perfil guarda los dos pesos de IK, flexión de tres articulaciones por dedo y apertura de los dedos. El rig aplica esos valores desde la pose importada cada fotograma.

| Arma | Contacto derecho XYZ | Contacto izquierdo XYZ | Pose |
| --- | --- | --- | --- |
| M5K | (0.019, −0.019, −0.014) | (0.001, 0.059, 0.225) | Mano derecha sobre el lateral de la empuñadura. Índice con flexión reducida. Izquierda bajo el guardamanos, con liberación y retorno durante la recarga. |
| R700 | (0.016, 0.006, −0.037) | (0.004, 0.043, 0.278) | Muñecas y codos propios para la culata y el guardamanos. Los dedos derechos tienen menos cierre que en el M5K. Conserva zoom y visor. |
| Cuchillo | (0, 0, 0) desde el centro de la empuñadura | (−0.229, −0.228, 0.554) desde la cámara | La derecha rodea la empuñadura con cinco dedos calibrados. El eje índice–meñique se alinea con la empuñadura. La izquierda permanece libre. Se ajustó el arco visual de ataque para reducir la flexión de muñeca. |

Las posiciones de los fusiles están en el espacio normalizado de sus montajes. Las guías de codo se expresan en espacio de cámara. Se conservaron las posiciones, rotaciones y escalas generales que estaban guardadas al comenzar esta fase, incluido el ajuste del usuario al cuchillo. La presentación incluye reposo, marcha, carrera, apuntado, disparo, recarga, equipamiento y guardado cuando correspondan. El guardado es visual y cede de inmediato si el arma entrante ya dispara o recarga.

## Weapon Visual Calibration

**Tools → Strike Zone → Weapon Visual Calibration** abre la copia de trabajo del perfil. La vista de primera persona usa la lente de pose. Las vistas frontal y lateral mueven la cámara de inspección y conservan la pose calculada. La iluminación reforzada existe en la escena de previsualización.

Activa **Gizmos** y arrastra el punto de la mano o del codo seleccionado. El arrastre se realiza en el plano de la vista activa. Las vistas ortográficas facilitan los cambios de profundidad. En el panel se editan la rotación, distancia de palma, articulaciones, peso de IK, hombros y montaje general. La distancia muñeca–objetivo indica si un agarre está al alcance del brazo. **Guardar esta arma** escribe solo el perfil seleccionado. **Restaurar guardado** recupera sus valores desde el asset persistente.

La herramienta y el juego instancian el mismo prefab de brazos y los mismos modelos, usan el mismo solucionador y las mismas curvas de pose. La herramienta muestrea también las curvas mecánicas importadas. La fuente de juego y de jugador Windows es `Resources/ViewWeapons/FirstPersonWeaponPoses.asset`. Setup Project carga y valida ese asset existente. La comprobación de guardado, reapertura y Setup dentro de Unity sigue pendiente.

## Pruebas e integridad

El [respaldo previo](../Backups/Grip115-20261207-103628) contiene 3115 archivos. Coincidieron por SHA-256 los 61 archivos de audio, un mixer y los 62 metadatos correspondientes. El inventario verifica los PNG, el menú de equipamiento, los prefabs y escenarios originales, las fuentes de audio, las reglas de combate y los sistemas de red y servidor. [Huellas iniciales](../Backups/Grip115-20261207-103628/Audio-SHA256-before.txt) · [Huellas finales](../Logs/Grip115-Audio-SHA256-after.txt) · [Inventario](../Logs/Grip115-Changes.log)

| Comprobación | Resultado |
| --- | --- |
| Compilación estática | Runtime, editor, Edit Mode, Play Mode y fuentes de jugador Windows compilaron con Roslyn y las referencias de Unity. [Registro](../Logs/Grip115-Compile.log) |
| Alcance, orientación y transiciones | 1872 muestras matemáticas por fusil y 1638 para el cuchillo. Alcance máximo 0,534 m, 0,576 m y 0,459 m, respectivamente. Los ángulos máximos entre antebrazo y línea de nudillos fueron 35,7°, 34,5° y 67,4°. El cálculo de giro quedó dentro de la corrección de 32° aplicada al antebrazo proximal. Con muestras cada 5 % de la animación y aspecto 16:9, el mayor cambio de rotación entre muestras fue 8,5°. [Geometría](../Logs/Grip115-GeometryCheck.log) · [Torsión](../Logs/Grip115-TwistCheck.log) · [Continuidad](../Logs/Grip115-ContinuityCheck.log) |
| Dedos y empuñadura | Se comprobaron las 30 articulaciones por perfil, sus ejes y la relación aproximada de las falanges derechas con la sección de la empuñadura del OBJ. La comprobación por huesos no mide la intersección de la malla del guante. [Cuchillo](../Logs/Grip115-KnifeContact.log) |
| Unity Edit Mode | Se añadieron comprobaciones de los cuatro objetivos, posición de muñecas y sus ejes en reposo, ataque, recuperación, carrera, apuntado, recarga y guardado. LicenseClient-Lenovo rechazó el canal y agotó el plazo. [Registro](../Logs/Grip115-EditMode.log) |
| Play Mode y aceptación visual | El canal de licencias agotó el plazo antes de Play Mode. Revisar cada arma en primera persona con Idle primero y después las transiciones. Se requiere observar el contacto de dedos, la malla de los guantes, la continuidad, los codos, el encuadre y el clipping en TrainingGround. [Registro](../Logs/Grip115-PlayMode.log) |
| Setup, reapertura y Windows x64 | El intento de Setup y build quedó bloqueado durante la inicialización de LicenseClient-Lenovo. La reapertura, el ejecutable y su inventario siguen pendientes. [Registro](../Logs/Grip115-Setup-Windows.log) |

Las tres capturas mencionadas en la solicitud no estuvieron accesibles en la sesión. El diagnóstico se basó en el prefab, sus controladores, las mallas instaladas y las transformaciones de v1.1.4.

## Archivos modificados

- `Assets/_StrikeZone/Scripts/Combat/{WeaponArmIk,FirstPersonWeaponRig,FirstPersonWeaponPoses,AnimatedRig,CombatWeaponMount}.cs` y el .meta nuevo de `WeaponArmIk.cs`.
- `Assets/_StrikeZone/Resources/ViewWeapons/FirstPersonWeaponPoses.asset`, `Assets/_StrikeZone/Editor/{WeaponVisualCalibration,ProjectSetup}.cs` y `ProjectSettings/ProjectSettings.asset`.
- `Assets/_StrikeZone/Tests/EditMode/ExternalWeaponTests.cs` y los informes en `Docs/`.
