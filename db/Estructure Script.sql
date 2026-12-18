USE [TecnovaSupportTickets];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @UtcNow datetimeoffset(7) =
    TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00');

DECLARE @SeedTickets TABLE
(
    Id uniqueidentifier PRIMARY KEY,
    Title nvarchar(120),
    Description nvarchar(2000),
    Priority nvarchar(20),
    Status nvarchar(20),
    DaysAgo int,
    CreatedBy nvarchar(256)
);

INSERT INTO @SeedTickets
    (Id, Title, Description, Priority, Status, DaysAgo, CreatedBy)
VALUES
    ('10000000-0000-0000-0000-000000000001',
     N'No puedo ingresar al portal',
     N'El portal muestra un error al intentar iniciar sesión.',
     N'High', N'Open', 1, N'ana@empresa.com'),

    ('10000000-0000-0000-0000-000000000002',
     N'Restablecer contraseña',
     N'El enlace para restablecer la contraseña ha expirado.',
     N'Medium', N'Open', 2, N'carlos@empresa.com'),

    ('10000000-0000-0000-0000-000000000003',
     N'Error al cargar reportes',
     N'Los reportes tardan demasiado y terminan mostrando un error.',
     N'Critical', N'InProgress', 3, N'maria@empresa.com'),

    ('10000000-0000-0000-0000-000000000004',
     N'Actualizar datos de perfil',
     N'Necesito actualizar el teléfono asociado a mi perfil.',
     N'Low', N'Resolved', 5, N'pedro@empresa.com'),

    ('10000000-0000-0000-0000-000000000005',
     N'Acceso a cuenta anterior',
     N'Solicito cerrar el caso de acceso a mi cuenta anterior.',
     N'Medium', N'Closed', 8, N'lucia@empresa.com');

DECLARE @SeedComments TABLE
(
    Id uniqueidentifier PRIMARY KEY,
    TicketId uniqueidentifier,
    Text nvarchar(1000),
    MinutesAgo int,
    CreatedBy nvarchar(256)
);

INSERT INTO @SeedComments (Id, TicketId, Text, MinutesAgo, CreatedBy)
VALUES
    ('20000000-0000-0000-0000-000000000001',
     '10000000-0000-0000-0000-000000000001',
     N'Estamos revisando el problema de acceso.', 45, N'soporte@empresa.com'),

    ('20000000-0000-0000-0000-000000000002',
     '10000000-0000-0000-0000-000000000001',
     N'¿Podrías indicar qué navegador estás usando?', 30, N'soporte@empresa.com'),

    ('20000000-0000-0000-0000-000000000003',
     '10000000-0000-0000-0000-000000000002',
     N'Se envió un nuevo enlace de restablecimiento.', 60, N'soporte@empresa.com'),

    ('20000000-0000-0000-0000-000000000004',
     '10000000-0000-0000-0000-000000000003',
     N'El equipo técnico está analizando los tiempos de respuesta.', 90, N'admin@empresa.com'),

    ('20000000-0000-0000-0000-000000000005',
     '10000000-0000-0000-0000-000000000004',
     N'El teléfono del perfil fue actualizado.', 120, N'soporte@empresa.com'),

    ('20000000-0000-0000-0000-000000000006',
     '10000000-0000-0000-0000-000000000005',
     N'Caso cerrado a solicitud del usuario.', 180, N'soporte@empresa.com');

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Tickets
        (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    SELECT
        seed.Id,
        seed.Title,
        seed.Description,
        seed.Priority,
        seed.Status,
        DATEADD(DAY, -seed.DaysAgo, @UtcNow),
        DATEADD(DAY, -seed.DaysAgo, @UtcNow),
        seed.CreatedBy
    FROM @SeedTickets AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Tickets AS existing
        WHERE existing.Id = seed.Id
    );

    INSERT INTO dbo.Comments
        (Id, TicketId, Text, CreatedAt, CreatedBy)
    SELECT
        seed.Id,
        seed.TicketId,
        seed.Text,
        DATEADD(MINUTE, -seed.MinutesAgo, @UtcNow),
        seed.CreatedBy
    FROM @SeedComments AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Comments AS existing
        WHERE existing.Id = seed.Id
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

SELECT Id, Title, Priority, Status, CreatedBy
FROM dbo.Tickets
WHERE Id IN (SELECT Id FROM @SeedTickets)


SELECT Id, TicketId, Text, CreatedBy
FROM dbo.Comments
WHERE Id IN (SELECT Id FROM @SeedComments)
ORDER BY CreatedAt;


SELECT  * from dbo.Tickets
ORDER BY UpdatedAt DESC;
select * from dbo.Comments
ORDER BY CreatedAt DESC;