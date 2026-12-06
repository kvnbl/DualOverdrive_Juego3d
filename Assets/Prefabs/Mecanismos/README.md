# Generadores reutilizables

Los objetos antiguos de la escena fueron reemplazados por instancias de GeneradorElectrico. Las conexiones y las zonas de acceso del recorrido se conservan: el puente necesita dos generadores y la compuerta necesita uno. Los identificadores antiguos se mantienen para conservar el progreso; sus nombres internos no aparecen en el juego.

- **PuertaConGenerador.prefab**: conjunto completo. Arrastrar a la escena y mover su padre. La puerta esta bloqueada y su generador interno la desbloquea y abre despues de tres disparos del dron controlado. Las hojas y el marco son solidos.
- **PuenteConGenerador.prefab**: conjunto completo. La posicion del hijo Puente en edicion es su altura final. Durante Play comienza mas abajo y sube al apagar el generador. Ajustar Desplazamiento Oculto y Segundos Despliegue en PuenteFabrica. Situar sus dos extremos entre superficies seguras: este prefab no crea las orillas del hueco.
- **GeneradorElectrico.prefab**: generador individual. En MecanismoDron arrastrar una PuertaIndustrial al campo Puerta o un PuenteFabrica al campo Puente. Puede conectar ambos. Si esos campos estan vacios, solo se apaga: necesita un destino o un EnlaceIndustrialDron para mover algo.

Puedes mover el generador de un conjunto sin romper su conexion interna. Para ampliar un puente o una puerta, modificar tambien los colliders. Las mallas son editables con ProBuilder y se guardan en Mallas; no borrar esa subcarpeta.

Zona De Acceso es opcional. Si se asigna un BoxCollider, el centro del dron debe estar dentro de su volumen al impactar para evitar activar mecanismos desde otro sector. Es un limite de posicion de disparo, no el collider del blanco. Dejar Identificador vacio en copias nuevas: se genera uno desde su ubicacion en la jerarquia. No copiar manualmente un mismo identificador a mecanismos independientes.

Para exigir varios generadores, crear un objeto con EnlaceIndustrialDron, agregar los generadores al arreglo Seguros y conectar Al Liberar al destino. En ese caso dejar vacios los campos Puerta y Puente de cada generador para que ninguno libere el destino antes de terminar el grupo.
