# Instrucciones

Convierte el cuestionario de abajo en un formulario de Google Forms en español. Entrega dos cosas:

1. **El script `.gs` (siempre):** un archivo de Google Apps Script completo que cree el formulario al ejecutarlo.
2. **El formulario:** créalo directamente solo si tienes acceso a Google Forms. Si no, dilo y entrega solo el script.

## Reglas del formulario

- Copia los textos y las opciones exactamente como están. No agregues, quites, combines ni reordenes nada.
- Incluye todas las preguntas, con su número, y márcalas como obligatorias.
- Es un formulario normal, no un cuestionario calificado: sin puntos ni respuestas correctas.
- Es anónimo: no recopiles correos, no limites a 1 respuesta y no agregues preguntas de nombre, matrícula o correo.
- Usa una sola página. Los encabezados "Bloque" son títulos visuales, no secciones con salto de página.
- No agregues la opción "Otro" con texto libre.
- Respeta el tipo de cada pregunta:

| En el cuestionario dice | En el script usa |
|---|---|
| elegir una | `addMultipleChoiceItem()` |
| elegir varias | `addCheckboxItem()` |
| respuesta corta | `addTextItem()` |
| Validación: número mayor o igual que 0 | `addTextItem()` con `requireNumberGreaterThanOrEqualTo(0)` y el mensaje de error indicado |
| Bloque | `addSectionHeaderItem()` |

## Reglas del script

- Usa solo `FormApp` y `Logger`, sin librerías externas.
- Si puedes crear archivos, guárdalo junto a este, con el mismo número inicial: `NN-crear-formulario.gs`. Si ya existe, actualízalo. Si no puedes, entrégalo en un solo bloque de código, listo para pegar en script.google.com.
- Pon las preguntas en una lista `CONTENIDO` al inicio, separada del código, para poder editarlas fácilmente.
- La función principal se llama `crearFormulario` y no recibe parámetros.
- Configura: `setIsQuiz(false)`, `setCollectEmail(false)`, `setLimitOneResponsePerUser(false)`, `setAllowResponseEdits(false)`, `setPublishingSummary(false)` y `setShowLinkToRespondAgain(false)`.
- Llama a `setRequireLogin(false)` dentro de un `try/catch`, porque falla en cuentas personales de Gmail.
- Al final, muestra con `Logger.log` el número de preguntas creadas, el enlace para editar y el enlace para responder.
- Escribe el script completo, sin omitir preguntas ni poner "...".

## Antes de entregar

Compara el script con el cuestionario, pregunta por pregunta, y dime:

- Cuántas preguntas tiene el cuestionario y cuántas crea el script. Deben coincidir.
- Qué instrucciones no pudiste aplicar, para configurarlas a mano.
- Qué errores encontraste en el cuestionario, como números repetidos o tipos faltantes. No los corrijas sin avisarme.

# Formulario

**Título:** Diagnóstico inicial: Desarrollo de videojuegos

**Descripción:** Este cuestionario es anónimo y no tiene calificación. Sirve para conocer tu nivel antes de empezar y ajustar la clase a lo que necesitan. Contesta con honestidad y sin buscar las respuestas: si no sabes algo, elige "No lo sé".

### 1. ¿Con qué frecuencia juegas videojuegos?
Tipo: opción múltiple (elegir una)
- Nunca o casi nunca
- Algunas veces al mes
- Algunas veces por semana
- Todos los días

### 2. ¿Qué géneros de videojuegos juegas?
Tipo: casillas de verificación (elegir varias)
- Acción o shooters
- Plataformas
- Aventura o RPG
- Puzzles
- Roguelike
- Estrategia
- Deportes o carreras
- Otro género
- No juego videojuegos

### 3. ¿Cuál es tu nivel de programación?
Tipo: opción múltiple (elegir una)
- Solo he escrito programa sencillos o tarea por mi cuenta
- Puedo hacer programas sencillos con condicionales, ciclos y funciones
- Puedo hacer programas con varias clases y archivos
- He hecho proyectos completos por mi cuenta o en equipo
- Uso IA la mayoria del tiempo

### 4. ¿Qué lenguajes has usado para hacer algún programa o proyecto?
Tipo: casillas de verificación (elegir varias)
- C#
- C o C++
- Java
- Python
- JavaScript o TypeScript
- Otro lenguaje
- Ninguno

### 5. ¿Qué tanto dominas la programación orientada a objetos (clases, herencia, interfaces)?
Tipo: opción múltiple (elegir una)
- No la conozco
- Conozco los conceptos, tome la clase 
- He usado clases y objetos en mis programas y en otras clases
- He usado herencia e interfaces para hacer mis propios proyectos

### 6. ¿Cómo has usado Git?
Tipo: opción múltiple (elegir una)
- Nunca lo he usado
- Solo para descargar o subir archivos
- Hago commits y push en mis proyectos o tareas
- Lo he usado para trabajos en equipo con ramas y resuelvo conflictos

### 7. ¿Cómo usas Git?
Tipo: opción múltiple (elegir varias)
- Lo uso en linea de comandos. 
- Lo uso con un GUI (Sourcetre, GitKraken, Magit, etc)
- Lo uso dentro de IDE con el que programo (VScode)
- Solo uso los comandos de git que estan en los repositorios que bajo.
- Nunca lo he usado

### 8. ¿Has hecho un videojuego?
Tipo: opción múltiple (elegir una)
- No, nunca
- Empecé uno, pero no lo terminé
- Sí, uno sencillo siguiendo un tutorial o para una clase
- Sí, uno vibecodeando duro

### 9. ¿Qué motores o herramientas has usado para hacer videojuegos?
Tipo: casillas de verificación (elegir varias)
- Unity
- Unreal Engine
- Godot
- Phaser
- Roblox Studio
- Pygame u otra biblioteca de código
- Otra herramienta
- Ninguna

### 10. ¿Qué has hecho en Unity?
Tipo: casillas de verificación (elegir varias)
- Crear una escena con GameObjects y componentes
- Crear una escena con GameObjects programados con codigo manual en scripts en C#
- Usar físicas y colisiones
- Hacer animaciones con el Animator Controller
- Hacer menús o un HUD
- Lo use para vibecodear un juego
- Nunca he usado Unity

### 11. ¿Qué has hecho para crear assets (arte, modelos, sonido)?
Tipo: casillas de verificación (elegir varias)
- Dibujar sprites o pixel art
- Modelar o animar en 3D
- Crear o editar música o efectos de sonido
- Generar assets con herramientas de IA
- Descargar assets ya hechos
- Nada de lo anterior

### 12. ¿Qué hace el game loop de un videojuego?
Tipo: opción múltiple (elegir una)
- Reinicia el nivel cada vez que el jugador pierde
- Lee los controles, actualiza el juego y dibuja la pantalla, una y otra vez
- Repite la música de fondo
- Carga todos los niveles al abrir el juego
- No lo sé

### 13. ¿Para qué se multiplica la velocidad de un personaje por el tiempo entre cuadros (delta time)?
Tipo: opción múltiple (elegir una)
- Para que el juego use menos memoria
- Para que el personaje acelere poco a poco
- Para que se mueva a la misma velocidad aunque cambien los cuadros por segundo
- Para detectar mejor las colisiones
- No lo sé

### 14. Un enemigo está en (2, 3) y el jugador en (5, 7). ¿A qué distancia están?
Tipo: opción múltiple (elegir una)
- 4
- 5
- 7
- 25
- No lo sé

### 15. Un enemigo debe perseguir al jugador a una velocidad constante. ¿Cómo obtienes su dirección de movimiento?
Tipo: opción múltiple (elegir una)
- Sumo las dos posiciones
- Resto la posición del jugador a la del enemigo y normalizo el resultado
- Resto la posición del enemigo a la del jugador y normalizo el resultado
- Multiplico las dos posiciones
- No lo sé

### 16. ¿Podrías explicarle a un compañero qué es una máquina de estados finitos?
Tipo: opción múltiple (elegir una)
- Nunca había escuchado el término
- Lo he escuchado, pero no sé qué es
- Tengo una idea general
- Sí, podría explicarlo y programar una

### 17. ¿Qué sabes sobre el GDD (Game Design Document)?
Tipo: opción múltiple (elegir una)
- Nunca había escuchado el término
- Lo he escuchado, pero no sé qué contiene
- Sé qué contiene, pero nunca he escrito uno
- He escrito uno

### 18. ¿Qué parte de hacer un videojuego te interesa más?
Tipo: opción múltiple (elegir una)
- Programación
- Diseño de mecánicas y niveles
- Arte y animación
- Historia y personajes
- Música y sonido
- Todavía no lo sé

### 19. ¿Qué crees que se te va a dificultar más?
Tipo: opción múltiple (elegir una)
- Programar
- Las matemáticas
- Aprender a usar Unity
- El arte y las animaciones
- Tener una idea para el juego
- Terminar el juego a tiempo
- Todavía no lo sé

### 20. ¿Qué videojuego te gustaría poder hacer al terminar el curso?
Tipo: respuesta corta
