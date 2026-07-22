-- Crear base de datos
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = 'Dux')
BEGIN
    USE master;
    
    ALTER DATABASE Dux
    SET SINGLE_USER
    WITH ROLLBACK IMMEDIATE;
    DROP DATABASE Dux;
END
GO

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name='Dux')
    CREATE DATABASE Dux;
GO

USE Dux;
GO

-- Tabla de usuarios (solo almacena datos)
CREATE TABLE Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Username NVARCHAR(50) UNIQUE NOT NULL,
    Email NVARCHAR(100) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 DEFAULT GETUTCDATE(),
    DeactivatedAt DATETIME2 NULL,
    PasswordResetToken NVARCHAR(255) NULL,
    ResetTokenExpires DATETIME2 NULL
);
GO

-- Tabla para sesiones (solo almacena datos de conexión)
CREATE TABLE UserSessions (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    ConnectionId NVARCHAR(255) NOT NULL,
    IsConnected BIT DEFAULT 0,
    LastConnection DATETIME2 DEFAULT GETUTCDATE(),
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
GO

-- Tabla para mensajes privados (solo almacena datos)
CREATE TABLE PrivateMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    SenderId UNIQUEIDENTIFIER NOT NULL,
    ReceiverId UNIQUEIDENTIFIER NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    IsRead BIT DEFAULT 0,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (SenderId) REFERENCES Users(Id) ON DELETE NO ACTION,
    FOREIGN KEY (ReceiverId) REFERENCES Users(Id) ON DELETE NO ACTION
);
GO

-- Tabla para grupos de chat (solo almacena datos)
CREATE TABLE ChatGroups (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    GroupName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(255) NULL,
    CreatedBy UNIQUEIDENTIFIER NOT NULL,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (CreatedBy) REFERENCES Users(Id) ON DELETE NO ACTION
);
GO

-- Tabla para miembros de grupos (relación muchos a muchos)
CREATE TABLE GroupMembers (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    GroupId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    JoinedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (GroupId) REFERENCES ChatGroups(Id) ON DELETE CASCADE,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    UNIQUE (GroupId, UserId)
);
GO

-- Tabla para mensajes grupales (solo almacena datos)
CREATE TABLE GroupMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    GroupId UNIQUEIDENTIFIER NOT NULL,
    SenderId UNIQUEIDENTIFIER NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (GroupId) REFERENCES ChatGroups(Id) ON DELETE CASCADE,
    FOREIGN KEY (SenderId) REFERENCES Users(Id) ON DELETE NO ACTION
);
GO

-- Índices para mejorar rendimiento en consultas frecuentes
CREATE INDEX IX_Users_Email ON Users(Email);
CREATE INDEX IX_Users_Username ON Users(Username);
CREATE INDEX IX_PrivateMessages_SenderReceiver ON PrivateMessages(SenderId, ReceiverId);
CREATE INDEX IX_PrivateMessages_CreatedAt ON PrivateMessages(CreatedAt);
CREATE INDEX IX_UserSessions_UserId ON UserSessions(UserId);
CREATE INDEX IX_UserSessions_ConnectionId ON UserSessions(ConnectionId);
CREATE INDEX IX_GroupMessages_GroupId ON GroupMessages(GroupId);
CREATE INDEX IX_GroupMembers_UserId ON GroupMembers(UserId);
GO

-- Insertar datos de ejemplo para pruebas
-- Contraseña para todos los usuarios: "password123" (hash BCrypt)
INSERT INTO Users (Id, Username, Email, PasswordHash) 
VALUES 
('11111111-1111-1111-1111-111111111111', 'admin', 'admin@chat.com', '$2a$11$XO5sNLzY/Yq/eSicuV.5UOFoGInkyPhEW8WlUOZLrhBy4jMQwwHyG'),
('22222222-2222-2222-2222-222222222222', 'walter', 'walter@chat.com', '$2a$11$XO5sNLzY/Yq/eSicuV.5UOFoGInkyPhEW8WlUOZLrhBy4jMQwwHyG'),
('33333333-3333-3333-3333-333333333333', 'alejandro', 'alejandro@chat.com', '$2a$11$XO5sNLzY/Yq/eSicuV.5UOFoGInkyPhEW8WlUOZLrhBy4jMQwwHyG');

-- Crear grupo General
INSERT INTO ChatGroups (Id, GroupName, Description, CreatedBy)
VALUES ('00000000-0000-0000-0000-000000000000', 'General', 'General chat for all users', '11111111-1111-1111-1111-111111111111');

-- Agregar a todos los usuarios al grupo General
INSERT INTO GroupMembers (Id, GroupId, UserId)
SELECT 
    NEWID(),
    '00000000-0000-0000-0000-000000000000',
    Id
FROM Users;

GO