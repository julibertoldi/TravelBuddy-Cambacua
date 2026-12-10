# Manual de usuario — TravelBuddy

## 1. Introducción

TravelBuddy permite buscar ciudades, guardarlas en una lista personal, calificarlas,
compartir experiencias de viaje y recibir notificaciones. Existen dos roles: **Usuario** y
**Administrador**.

Acceso: http://localhost:4200

## 2. Acceso al sistema

### 2.1 Registro
1. En la pantalla de inicio de sesión, seleccionar **Registrarse**.
2. Completar nombre de usuario, correo electrónico y contraseña.
3. Confirmar. La cuenta se crea con el rol Usuario.

![Registro](img/01-registro.png)

La contraseña debe cumplir la política vigente (mayúscula, minúscula, número y símbolo).

### 2.2 Inicio de sesión
Ingresar nombre de usuario (o correo) y contraseña, y presionar **Iniciar sesión**.

![Inicio de sesión](img/02-login.png)

### 2.3 Cierre de sesión
Desde el menú del usuario (esquina superior derecha), seleccionar **Cerrar sesión**.

## 3. Mi perfil

Menú lateral: **Mi Perfil**.

- Editar nombre, apellido, correo y preferencias.
- El nombre de usuario no puede modificarse.
- **Foto de perfil:** elegir un archivo JPEG, PNG o WebP de hasta 2 MiB; se muestra una
  vista previa. **Quitar foto** restablece la imagen por defecto.
- Guardar con **Guardar cambios**.

![Mi perfil](img/03-perfil.png)

### 3.1 Cambiar contraseña
En la sección de contraseña, ingresar la actual, la nueva y su confirmación.

### 3.2 Eliminar cuenta
Presionar **Eliminar cuenta**, confirmar e ingresar la contraseña actual. La operación es
irreversible y cierra la sesión.

### 3.3 Perfil público de otros usuarios
Al seleccionar el nombre de un autor (en calificaciones o experiencias) se muestra su
nombre y foto.

![Perfil público](img/04-perfil-publico.png)

## 4. Ciudades

Menú lateral: **Ciudades**.

### 4.1 Destinos sugeridos
Al ingresar se muestran ciudades sugeridas, sin necesidad de buscar.

### 4.2 Búsqueda
Filtros disponibles:
- Nombre (parcial o completo).
- País (lista de países).
- Región (se habilita al elegir un país).
- Población mínima.

Presionar **Buscar**. Si la API externa alcanza su límite de consultas, se informa y se
puede reintentar unos segundos después.

![Búsqueda](img/05-busqueda.png)

### 4.3 Detalle
**Ver detalle** muestra nombre, país, región, población, coordenadas e imagen.

![Detalle](img/06-detalle.png)

### 4.4 Guardar en favoritos
**Guardar en mis favoritos** incorpora el destino a la lista personal. El botón cambia a
"Guardado" cuando ya está en la lista.

## 5. Mis favoritos

Menú lateral: **Mis Favoritos**.

- Lista los destinos guardados con su información básica y la fecha de última actualización.
- Permite quitar un destino y acceder a su reseña.

![Favoritos](img/07-favoritos.png)

## 6. Calificaciones y reseñas

Menú lateral: **Calificaciones y Reseñas**.

1. Seleccionar un destino de la lista.
2. Se muestran el promedio de la comunidad, la cantidad de calificaciones y los
   comentarios de todos los usuarios, con su autor.
3. Para calificar: elegir de 1 a 5 estrellas, escribir título y comentario, y publicar.
4. Cada usuario puede calificar un destino una sola vez.
5. Solo el autor puede editar o eliminar su calificación.

![Calificaciones](img/08-calificaciones.png)

## 7. Experiencias

Menú lateral: **Experiencias**.

- **Nueva experiencia:** elegir destino, título, contenido, valoración (de Mala a Excelente)
  y palabras clave.
- **Filtros:** destino, valoración (positiva, neutral, negativa) y palabra clave.
- Se visualizan las experiencias de todos los usuarios; **Editar** y **Eliminar** solo
  aparecen en las propias.

![Experiencias](img/09-experiencias.png)

## 8. Notificaciones

### 8.1 Panel de inicio
En la pantalla principal se muestran las novedades no leídas de la última semana. Cada
aviso puede marcarse como leído (y volver a marcarse como no leído).

### 8.2 Configuración
Menú lateral: **Configuración Notificaciones**.
- Activar o desactivar avisos de eventos próximos, de nuevas reseñas y por correo.
- Elegir la frecuencia: inmediata o resumen semanal.
- Consultar el historial.

![Notificaciones: configuración](img/10-11-notificaciones.png)

El sistema revisa diariamente los destinos y eventos de la lista de seguimiento y genera
avisos según las preferencias.

## 9. Funciones del administrador

El rol Administrador accede además a las siguientes opciones.

### 9.1 Gestión de usuarios
Menú **Administración > Gestión de identidad > Usuarios**:
- Crear usuarios y asignar roles.
- Editar datos (excepto el nombre de usuario) y eliminar usuarios.
- **Acciones > Subir foto** para cargar la foto de perfil de un usuario.

![Usuarios](img/13-admin-panel.png)

### 9.2 Panel de administración
Menú **Panel Admin**:
- Total de búsquedas, destinos más consultados y destinos guardados.
- Métricas de la API externa: llamadas, tiempo promedio y errores.
- Últimas llamadas fallidas y excepciones internas.
- Auditoría de acciones críticas (altas y bajas de favoritos y calificaciones, gestión de
  usuarios y roles, intentos de inicio de sesión fallidos).
- Exportación de la bitácora en CSV.

![Panel](img/14-admin-auditoria.png)

## 10. Mensajes frecuentes

| Mensaje | Causa | Acción |
|---|---|---|
| Demasiadas consultas | Límite del plan gratuito de GeoDB | Esperar unos segundos |
| El nombre de usuario no se puede modificar | Regla del sistema | No aplica |
| Ya calificaste este destino | Una calificación por destino | Editar la existente |
| 403 / acceso denegado | Función exclusiva del administrador | Ingresar con un administrador |