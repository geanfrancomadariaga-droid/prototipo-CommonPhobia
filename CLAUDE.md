# CommonPhobia

Prototipo de juego 2D en Unity. Lo hago yo solo y es la base de algo más
grande, así que prefiero decisiones que aguanten crecer antes que atajos.

## Qué es el juego

Vista lateral. Camino por un ambiente en pixel art, tipo una casa, y al
acercarme a un personaje se abre una conversación. Los diálogos se ven como
burbujas de chat apiladas que empujan a las anteriores hacia arriba, con
retratos grandes de los personajes a los costados: el que habla a color y el
otro en gris. Los retratos no son pixel art, son dibujos limpios y nítidos.
Las conversaciones son lineales pero usan variables.

Es solo para PC con Windows. No hay móvil ni controles táctiles. Entrada por
teclado.

## Entorno

- Unity 6.3 LTS (6000.3.27f1), plantilla Universal 2D (URP)
- Windows, PowerShell
- Proyecto en C:\Unity\Projects\prototipo-CommonPhobia
- Repositorio: github.com/geanfrancomadariaga-droid/prototipo-CommonPhobia, rama main
- Input System nuevo. Active Input Handling está en Both por comodidad, pero
  el código nuevo usa el sistema nuevo, no Input.GetAxis
- Diálogos con Yarn Spinner 3

## Arquitectura que ya decidí

Dos capas de render. Esto no se cambia sin hablarlo antes conmigo:

- El mundo va en una cámara con Pixel Perfect Camera, Reference Resolution
  320x180 y Asset Pixels Per Unit 32. Todo el arte del mundo se importa a 32
  PPU, filtro Point y sin compresión.
- Los retratos y las burbujas van en un Canvas aparte, en Screen Space
  Overlay, con Canvas Scaler a 1920x1080. Así los dibujos nítidos no pasan por
  la textura reducida del pixel perfect y no se pixelean.
- Un Canvas por función. Si hace falta un HUD o un menú de pausa, va en su
  propio Canvas.

## Dónde va cada cosa

Todo lo mío vive en `Assets/_Project`:

```
Art/Pixel  Art/Portraits  Art/UI  Audio  Prefabs  Scenes  Scripts  Yarn
```

Los scripts van en `Scripts`, separados en subcarpetas por sistema (Player,
Interaction, Dialogue).

## Reglas que no se rompen

1. Nunca edites a mano archivos `.unity`, `.asset`, `.prefab` ni `.meta`. Los
   gestiona Unity con GUIDs internos y tocarlos desde fuera rompe las
   referencias de la escena. Si hay que cambiar algo en la escena, usa el MCP
   de Unity o dime qué hacer en el editor.
2. Nunca muevas ni renombres assets desde el Explorador ni con comandos. Eso
   se hace desde la ventana Project de Unity, para que el `.meta` viaje con el
   archivo.
3. No commitees binarios (PNG, audio) hasta que hayamos configurado Git LFS.
   Avísame cuando toque.
4. `Library/`, `Temp/`, `Logs/` y `obj/` no van al repositorio. Ya están en el
   `.gitignore`.
5. Antes de un cambio grande, crea una rama. Commits pequeños y frecuentes.

## Cómo quiero que trabajes

Implementa en vez de explicarme paso a paso. Después de cada bloque, resúmeme
en pocas líneas qué hiciste y por qué, para que yo lo revise.

Frénate y pregúntame solo cuando la decisión sea difícil de revertir o cuando
afecte el arte que voy a producir.

Si algo que te pido no es buena idea para un proyecto que va a crecer, dímelo
directamente en vez de hacerlo sin más.

## Orden de prioridades

Primero jugable, después bonito. El objetivo inmediato es poder caminar,
acercarme a un personaje, que se abra una conversación y que avance línea a
línea. Para eso usa la vista de diálogo que Yarn Spinner trae de fábrica,
aunque se vea fea. El dialogue view con las burbujas apiladas y los retratos
viene después, cuando el bucle completo ya funcione.

El arte actual son placeholders. No pierdas tiempo en que se vea bien.
