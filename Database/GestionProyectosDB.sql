-- UNED 03101 - Proyecto 2
-- Base de datos del Sistema de Gestion de Proyectos y Tareas
-- SQL Server 2022 Express / SQL Server Management Studio
-- Ejecutar todo el script de una sola vez (F5).
-- Puede ejecutarse de nuevo sin duplicar las tablas ni los datos de ejemplo.

USE master;
GO

IF DB_ID(N'GestionProyectosDB') IS NULL
BEGIN
    CREATE DATABASE GestionProyectosDB;
END;
GO

USE GestionProyectosDB;
GO

-- 1. Roles
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(30) NOT NULL UNIQUE,
        Descripcion NVARCHAR(150) NULL
    );
END;
GO

-- 2. Estados para proyectos y tareas
IF OBJECT_ID(N'dbo.Estados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Estados
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(40) NOT NULL,
        EntidadAplicacion NVARCHAR(20) NOT NULL,
        CONSTRAINT UQ_Estados_Nombre_Entidad UNIQUE (Nombre, EntidadAplicacion),
        CONSTRAINT CK_Estados_Entidad CHECK (EntidadAplicacion IN (N'Proyecto', N'Tarea'))
    );
END;
GO

-- 3. Prioridades
IF OBJECT_ID(N'dbo.Prioridades', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Prioridades
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(20) NOT NULL UNIQUE
    );
END;
GO

-- 4. Usuarios
IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        Email NVARCHAR(150) NOT NULL UNIQUE,
        ContrasenaHash NVARCHAR(256) NOT NULL,
        IdRol INT NOT NULL,
        FechaRegistro DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        Activo BIT NOT NULL DEFAULT (1),
        CONSTRAINT FK_Usuarios_Roles FOREIGN KEY (IdRol)
            REFERENCES dbo.Roles(Id)
    );
END;
GO

-- 5. Proyectos
IF OBJECT_ID(N'dbo.Proyectos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Proyectos
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(150) NOT NULL,
        Descripcion NVARCHAR(1000) NOT NULL,
        FechaInicio DATE NOT NULL,
        FechaFinEstimada DATE NULL,
        IdEstado INT NOT NULL,
        IdResponsable INT NOT NULL,
        FechaCreacion DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Proyectos_Estados FOREIGN KEY (IdEstado)
            REFERENCES dbo.Estados(Id),
        CONSTRAINT FK_Proyectos_Responsable FOREIGN KEY (IdResponsable)
            REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_Proyectos_Fechas CHECK
            (FechaFinEstimada IS NULL OR FechaFinEstimada >= FechaInicio)
    );
END;
GO

-- 6. Tareas
IF OBJECT_ID(N'dbo.Tareas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tareas
    (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        IdProyecto INT NOT NULL,
        Titulo NVARCHAR(150) NOT NULL,
        Descripcion NVARCHAR(1000) NULL,
        IdAsignado INT NULL,
        IdEstado INT NOT NULL,
        IdPrioridad INT NOT NULL,
        FechaCreacion DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        FechaVencimiento DATE NULL,
        CONSTRAINT FK_Tareas_Proyectos FOREIGN KEY (IdProyecto)
            REFERENCES dbo.Proyectos(Id),
        CONSTRAINT FK_Tareas_Asignado FOREIGN KEY (IdAsignado)
            REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_Tareas_Estados FOREIGN KEY (IdEstado)
            REFERENCES dbo.Estados(Id),
        CONSTRAINT FK_Tareas_Prioridades FOREIGN KEY (IdPrioridad)
            REFERENCES dbo.Prioridades(Id)
    );
END;
GO

-- Indices para filtros, asignaciones e indicadores.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Proyectos_IdEstado' AND object_id = OBJECT_ID(N'dbo.Proyectos'))
    CREATE INDEX IX_Proyectos_IdEstado ON dbo.Proyectos(IdEstado);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Proyectos_IdResponsable' AND object_id = OBJECT_ID(N'dbo.Proyectos'))
    CREATE INDEX IX_Proyectos_IdResponsable ON dbo.Proyectos(IdResponsable);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tareas_IdProyecto_IdEstado' AND object_id = OBJECT_ID(N'dbo.Tareas'))
    CREATE INDEX IX_Tareas_IdProyecto_IdEstado ON dbo.Tareas(IdProyecto, IdEstado);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tareas_IdAsignado_IdEstado' AND object_id = OBJECT_ID(N'dbo.Tareas'))
    CREATE INDEX IX_Tareas_IdAsignado_IdEstado ON dbo.Tareas(IdAsignado, IdEstado);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tareas_IdPrioridad' AND object_id = OBJECT_ID(N'dbo.Tareas'))
    CREATE INDEX IX_Tareas_IdPrioridad ON dbo.Tareas(IdPrioridad);
GO

-- Catalogos iniciales.
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Nombre = N'Administrador')
    INSERT INTO dbo.Roles (Nombre, Descripcion) VALUES (N'Administrador', N'Lider y gestor de proyectos');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Nombre = N'Usuario')
    INSERT INTO dbo.Roles (Nombre, Descripcion) VALUES (N'Usuario', N'Miembro del equipo');

IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'Activo' AND EntidadAplicacion = N'Proyecto')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'Activo', N'Proyecto');
IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'Cerrado' AND EntidadAplicacion = N'Proyecto')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'Cerrado', N'Proyecto');

IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'Pendiente' AND EntidadAplicacion = N'Tarea')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'Pendiente', N'Tarea');
IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'En progreso' AND EntidadAplicacion = N'Tarea')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'En progreso', N'Tarea');
IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'Completada' AND EntidadAplicacion = N'Tarea')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'Completada', N'Tarea');
IF NOT EXISTS (SELECT 1 FROM dbo.Estados WHERE Nombre = N'Cancelada' AND EntidadAplicacion = N'Tarea')
    INSERT INTO dbo.Estados (Nombre, EntidadAplicacion) VALUES (N'Cancelada', N'Tarea');

IF NOT EXISTS (SELECT 1 FROM dbo.Prioridades WHERE Nombre = N'Alta')
    INSERT INTO dbo.Prioridades (Nombre) VALUES (N'Alta');
IF NOT EXISTS (SELECT 1 FROM dbo.Prioridades WHERE Nombre = N'Media')
    INSERT INTO dbo.Prioridades (Nombre) VALUES (N'Media');
IF NOT EXISTS (SELECT 1 FROM dbo.Prioridades WHERE Nombre = N'Baja')
    INSERT INTO dbo.Prioridades (Nombre) VALUES (N'Baja');
GO

-- Credenciales exclusivamente academicas. Hash PBKDF2-HMAC-SHA256:
-- formato PBKDF2$iteraciones$salBase64$hashBase64.
-- El codigo C# de autenticacion verificara este formato.
IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Email = N'admin@gestion.local')
BEGIN
    INSERT INTO dbo.Usuarios (Nombre, Email, ContrasenaHash, IdRol)
    VALUES (
        N'Administrador', N'admin@gestion.local',
        N'PBKDF2$120000$kEo7jcPDUCIFvnZAiy7IYA==$2KAe56uhNnzMVGNUrQmQT7urRRjeCz+lL9ohygTms3k=',
        (SELECT Id FROM dbo.Roles WHERE Nombre = N'Administrador')
    );
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Email = N'usuario@gestion.local')
BEGIN
    INSERT INTO dbo.Usuarios (Nombre, Email, ContrasenaHash, IdRol)
    VALUES (
        N'Usuario de prueba', N'usuario@gestion.local',
        N'PBKDF2$120000$y+WdqnZ8LNU0gptk39clEA==$Xxkt9kSoNv4ztdnzEjW4eJs39nLrClc+BqSBIqoUPV4=',
        (SELECT Id FROM dbo.Roles WHERE Nombre = N'Usuario')
    );
END;
GO

-- Proyecto y tareas de demostracion para comprobar el dashboard.
IF NOT EXISTS (SELECT 1 FROM dbo.Proyectos WHERE Nombre = N'Implementacion de soporte interno')
BEGIN
    INSERT INTO dbo.Proyectos
        (Nombre, Descripcion, FechaInicio, FechaFinEstimada, IdEstado, IdResponsable)
    VALUES
        (N'Implementacion de soporte interno',
         N'Organizar la atencion de solicitudes y tareas del departamento.',
         '2026-12-01', '2027-01-31',
         (SELECT Id FROM dbo.Estados WHERE Nombre = N'Activo' AND EntidadAplicacion = N'Proyecto'),
         (SELECT Id FROM dbo.Usuarios WHERE Email = N'admin@gestion.local'));
END;
GO

DECLARE @ProyectoId INT = (SELECT TOP (1) Id FROM dbo.Proyectos WHERE Nombre = N'Implementacion de soporte interno' ORDER BY Id);
DECLARE @UsuarioId INT = (SELECT Id FROM dbo.Usuarios WHERE Email = N'usuario@gestion.local');

IF NOT EXISTS (SELECT 1 FROM dbo.Tareas WHERE IdProyecto = @ProyectoId AND Titulo = N'Revisar estaciones de trabajo')
BEGIN
    INSERT INTO dbo.Tareas (IdProyecto, Titulo, Descripcion, IdAsignado, IdEstado, IdPrioridad, FechaVencimiento)
    VALUES (@ProyectoId, N'Revisar estaciones de trabajo', N'Verificar el estado del equipo.', @UsuarioId,
        (SELECT Id FROM dbo.Estados WHERE Nombre = N'Pendiente' AND EntidadAplicacion = N'Tarea'),
        (SELECT Id FROM dbo.Prioridades WHERE Nombre = N'Media'), '2026-12-20');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Tareas WHERE IdProyecto = @ProyectoId AND Titulo = N'Preparar plan de soporte')
BEGIN
    INSERT INTO dbo.Tareas (IdProyecto, Titulo, Descripcion, IdAsignado, IdEstado, IdPrioridad, FechaVencimiento)
    VALUES (@ProyectoId, N'Preparar plan de soporte', N'Definir actividades iniciales.', @UsuarioId,
        (SELECT Id FROM dbo.Estados WHERE Nombre = N'En progreso' AND EntidadAplicacion = N'Tarea'),
        (SELECT Id FROM dbo.Prioridades WHERE Nombre = N'Alta'), '2026-12-28');
END;
GO

-- Comprobacion final: debe devolver 6 filas (tablas) y 2 usuarios.
SELECT name AS Tabla FROM sys.tables
WHERE name IN (N'Roles', N'Usuarios', N'Proyectos', N'Tareas', N'Estados', N'Prioridades')
ORDER BY name;

SELECT U.Id, U.Nombre, U.Email, R.Nombre AS Rol, U.Activo
FROM dbo.Usuarios U INNER JOIN dbo.Roles R ON U.IdRol = R.Id
ORDER BY U.Id;

SELECT (SELECT COUNT(*) FROM dbo.Proyectos) AS TotalProyectos,
       (SELECT COUNT(*) FROM dbo.Tareas) AS TotalTareas;
GO
