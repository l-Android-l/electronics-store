-- ============================================================
--  Магазин электротехники — скрипт создания базы данных
--  Схема соответствует EF-модели (Model2.edmx): товары, карточки,
--  категории, клиенты, сотрудники, заказы и история покупок.
--
--  Как запустить:
--    SSMS: открыть файл, подключиться к серверу, F5.
--    sqlcmd: sqlcmd -S <сервер> -E -f 65001 -i create_database.sql
--
--  Скрипт можно запускать повторно: база и таблицы создаются,
--  только если их ещё нет, демо-данные не дублируются.
--  Демо-доступы: admin / admin123 (сотрудник), client / client123.
-- ============================================================

IF DB_ID(N'Магазин электротехники') IS NULL
BEGIN
    CREATE DATABASE [Магазин электротехники] COLLATE Cyrillic_General_CI_AS;
END
GO

USE [Магазин электротехники];
GO

-- ---------- таблицы ----------

IF OBJECT_ID(N'dbo.Заказ', N'U') IS NULL
CREATE TABLE [dbo].[Заказ] (
    [ID_Заказа]     INT        NOT NULL,
    [ID_Товара]     INT        NULL,
    [ID_Клиента]    INT        NULL,
    [ID_Сотрудника] INT        NULL,
    [Количество]    NCHAR (10) NULL,
    [Цена]          MONEY      NULL,
    [Назнвание]     TEXT       NULL,
    [Дата]          DATETIME   NULL,
    [Статус]        TEXT       NULL,
    [ID_Истории]    INT        NULL,
    [IsSelected]    BIT        NULL,
    CONSTRAINT [PK_Запрос] PRIMARY KEY CLUSTERED ([ID_Заказа] ASC)
);
GO

IF OBJECT_ID(N'dbo.История_покупок', N'U') IS NULL
CREATE TABLE [dbo].[История_покупок] (
    [ID_Заказа]     INT        NULL,
    [ID_Товара]     INT        NULL,
    [ID_Клиента]    INT        NULL,
    [ID_Сотрудника] INT        NULL,
    [Количество]    NCHAR (10) NULL,
    [Цена]          MONEY      NULL,
    [Назнвание]     TEXT       NULL,
    [Дата]          DATETIME   NULL,
    [Статус]        TEXT       NULL,
    [ID_Истории]    INT        NOT NULL,
    CONSTRAINT [PK_История_покупок] PRIMARY KEY CLUSTERED ([ID_Истории] ASC)
);
GO

IF OBJECT_ID(N'dbo.Карточка_товара', N'U') IS NULL
CREATE TABLE [dbo].[Карточка_товара] (
    [ID_Карточки]    INT   NOT NULL,
    [Картинка]       IMAGE NULL,
    [Назнвание]      TEXT  NULL,
    [Цена]           MONEY NULL,
    [Описание]       TEXT  NULL,
    [Характеристики] TEXT  NULL,
    [Отзывы]         TEXT  NULL,
    CONSTRAINT [PK_Карточка_товара_1] PRIMARY KEY CLUSTERED ([ID_Карточки] ASC)
);
GO

IF OBJECT_ID(N'dbo.Клиенты', N'U') IS NULL
CREATE TABLE [dbo].[Клиенты] (
    [ID_Клиента] INT        NOT NULL,
    [ID_Заказа]  INT        NULL,
    [Никнейм]    TEXT       NULL,
    [Логин]      NCHAR (10) NULL,
    [Пароль]     NCHAR (10) NULL,
    CONSTRAINT [PK_Клиенты] PRIMARY KEY CLUSTERED ([ID_Клиента] ASC)
);
GO

IF OBJECT_ID(N'dbo.Никултитул', N'U') IS NULL
CREATE TABLE [dbo].[Никултитул] (
    [ID_Товара] INT   NOT NULL,
    [Цена]      MONEY NULL,
    CONSTRAINT [PK_Никултитул] PRIMARY KEY CLUSTERED ([ID_Товара] ASC)
);
GO

IF OBJECT_ID(N'dbo.Сотрудники', N'U') IS NULL
CREATE TABLE [dbo].[Сотрудники] (
    [ID_Сотрудника]   INT        NOT NULL,
    [ID_Заказа]       INT        NULL,
    [ФИО_Cотрудника]  TEXT       NULL,
    [Логин]           NCHAR (10) NULL,
    [Пароль]          NCHAR (10) NULL,
    [Должность]       TEXT       NULL,
    [Дата_рождения]   DATE       NULL,
    [Дата_найма]      DATE       NULL,
    [Дата_увальнения] DATE       NULL,
    CONSTRAINT [PK_Сотрудники] PRIMARY KEY CLUSTERED ([ID_Сотрудника] ASC)
);
GO

IF OBJECT_ID(N'dbo.Справочник_Должностей', N'U') IS NULL
CREATE TABLE [dbo].[Справочник_Должностей] (
    [ID_Должности] INT  NOT NULL,
    [Должность]    TEXT NULL,
    CONSTRAINT [PK_Справочник_Должностей] PRIMARY KEY CLUSTERED ([ID_Должности] ASC)
);
GO

IF OBJECT_ID(N'dbo.Справочник_Категории', N'U') IS NULL
CREATE TABLE [dbo].[Справочник_Категории] (
    [ID_Категории] INT  NOT NULL,
    [Категория]    TEXT NULL,
    CONSTRAINT [PK_Справочник_Категории] PRIMARY KEY CLUSTERED ([ID_Категории] ASC)
);
GO

IF OBJECT_ID(N'dbo.Товары', N'U') IS NULL
CREATE TABLE [dbo].[Товары] (
    [ID_Товара]    INT   NOT NULL,
    [Назнвание]    TEXT  NULL,
    [Количество]   INT   NULL,
    [Цена]         MONEY NULL,
    [Категория]    TEXT  NULL,
    [ID_Категории] INT   NULL,
    [ID_Карточки]  INT   NULL,
    CONSTRAINT [PK_Товары] PRIMARY KEY CLUSTERED ([ID_Товара] ASC)
);
GO

-- ---------- внешние ключи ----------

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Заказ_Сотрудники')
ALTER TABLE [dbo].[Заказ] WITH NOCHECK
    ADD CONSTRAINT [FK_Заказ_Сотрудники] FOREIGN KEY ([ID_Сотрудника]) REFERENCES [dbo].[Сотрудники] ([ID_Сотрудника]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Заказ_Клиенты')
ALTER TABLE [dbo].[Заказ] WITH NOCHECK
    ADD CONSTRAINT [FK_Заказ_Клиенты] FOREIGN KEY ([ID_Клиента]) REFERENCES [dbo].[Клиенты] ([ID_Клиента]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Заказ_Товары')
ALTER TABLE [dbo].[Заказ] WITH NOCHECK
    ADD CONSTRAINT [FK_Заказ_Товары] FOREIGN KEY ([ID_Товара]) REFERENCES [dbo].[Товары] ([ID_Товара]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Заказ_История_покупок')
ALTER TABLE [dbo].[Заказ] WITH NOCHECK
    ADD CONSTRAINT [FK_Заказ_История_покупок] FOREIGN KEY ([ID_Истории]) REFERENCES [dbo].[История_покупок] ([ID_Истории]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Клиенты_Заказ')
ALTER TABLE [dbo].[Клиенты] WITH NOCHECK
    ADD CONSTRAINT [FK_Клиенты_Заказ] FOREIGN KEY ([ID_Заказа]) REFERENCES [dbo].[Заказ] ([ID_Заказа]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Сотрудники_Заказ')
ALTER TABLE [dbo].[Сотрудники] WITH NOCHECK
    ADD CONSTRAINT [FK_Сотрудники_Заказ] FOREIGN KEY ([ID_Заказа]) REFERENCES [dbo].[Заказ] ([ID_Заказа]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Справочник_Должностей_Сотрудники1')
ALTER TABLE [dbo].[Справочник_Должностей] WITH NOCHECK
    ADD CONSTRAINT [FK_Справочник_Должностей_Сотрудники1] FOREIGN KEY ([ID_Должности]) REFERENCES [dbo].[Сотрудники] ([ID_Сотрудника]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Товары_Справочник_Категории1')
ALTER TABLE [dbo].[Товары] WITH NOCHECK
    ADD CONSTRAINT [FK_Товары_Справочник_Категории1] FOREIGN KEY ([ID_Категории]) REFERENCES [dbo].[Справочник_Категории] ([ID_Категории]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Товары_Карточка_товара')
ALTER TABLE [dbo].[Товары] WITH NOCHECK
    ADD CONSTRAINT [FK_Товары_Карточка_товара] FOREIGN KEY ([ID_Карточки]) REFERENCES [dbo].[Карточка_товара] ([ID_Карточки]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Товары_Никултитул')
ALTER TABLE [dbo].[Товары] WITH NOCHECK
    ADD CONSTRAINT [FK_Товары_Никултитул] FOREIGN KEY ([ID_Товара]) REFERENCES [dbo].[Никултитул] ([ID_Товара]);
GO

-- ---------- демо-данные ----------

IF NOT EXISTS (SELECT 1 FROM dbo.Сотрудники)
BEGIN
    INSERT INTO dbo.Сотрудники
        (ID_Сотрудника, ID_Заказа, ФИО_Cотрудника, Логин, Пароль, Должность, Дата_рождения, Дата_найма, Дата_увальнения)
    VALUES
        (1, NULL, N'Яковлев Андрей Сергеевич', N'admin', N'admin123', N'Администратор', '2004-05-12', '2026-01-12', NULL),
        (2, NULL, N'Смирнова Ольга', N'manager', N'manager123', N'Менеджер', '2001-09-03', '2025-11-04', NULL);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Справочник_Должностей)
BEGIN
    INSERT INTO dbo.Справочник_Должностей (ID_Должности, Должность) VALUES
        (1, N'Администратор'),
        (2, N'Менеджер');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Клиенты)
BEGIN
    INSERT INTO dbo.Клиенты (ID_Клиента, ID_Заказа, Никнейм, Логин, Пароль) VALUES
        (1, NULL, N'Иван Петров', N'client', N'client123'),
        (2, NULL, N'Анна Ковалёва', N'anna', N'anna123');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Справочник_Категории)
BEGIN
    INSERT INTO dbo.Справочник_Категории (ID_Категории, Категория) VALUES
        (1, N'Электроустановочные изделия'),
        (2, N'Кабель и провод'),
        (3, N'Защитная автоматика'),
        (4, N'Освещение'),
        (5, N'Измерительные приборы'),
        (6, N'Инструмент');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Карточка_товара)
BEGIN
    INSERT INTO dbo.Карточка_товара
        (ID_Карточки, Картинка, Назнвание, Цена, Описание, Характеристики, Отзывы)
    VALUES
        (1, NULL, N'Розетка Legrand Valena Life', 349.00,
         N'Розетка с заземлением и шторками, белый пластик. Подходит для скрытой установки.',
         N'16 А, 250 В, IP20, механизм + рамка', NULL),
        (2, NULL, N'Выключатель Schneider Electric', 429.00,
         N'Одноклавишный выключатель с подсветкой, серия AtlasDesign.',
         N'10 А, 250 В, IP20, скрытая установка', NULL),
        (3, NULL, N'Кабель ВВГнг 3×2,5', 189.00,
         N'Медный силовой кабель с ПВХ-изоляцией, не распространяющий горение.',
         N'3 жилы, 2,5 мм², 660 В, ГОСТ 31996-2012', N'Андрей:::Брал на разводку кухни, изоляция плотная, не перегибается на морозе.'),
        (4, NULL, N'Автомат ABB S201 C16', 890.00,
         N'Модульный автоматический выключатель на 16 А для защиты линий освещения.',
         N'1P, 16 А, характеристика C, 6 кА', NULL),
        (5, NULL, N'Светильник LED Feron 12 Вт', 649.00,
         N'Накладной светильник для ванной и коридора, тёплый белый свет.',
         N'12 Вт, 900 лм, 3000 К, IP44', NULL),
        (6, NULL, N'Удлинитель Pilot 5 гнёзд', 989.00,
         N'Удлинитель с защитой от перегрузки, кабель 3 метра, белый.',
         N'5 розеток, 3 м, 16 А, защита от перегрузки', NULL),
        (7, NULL, N'Стабилизатор Ресанта ACH-1000', 5390.00,
         N'Стабилизатор напряжения для дома и дачи, защита от перегрузки.',
         N'1000 ВА, 220 В, 50 Гц, настенный', NULL),
        (8, NULL, N'Мультиметр UNI-T UT139C', 7190.00,
         N'Цифровой мультиметр с True RMS, автоподбором диапазона и подсветкой.',
         N'6000 отсчётов, True RMS, CAT III 600 В', NULL);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Никултитул)
BEGIN
    INSERT INTO dbo.Никултитул (ID_Товара, Цена) VALUES
        (1, 349.00),
        (2, 429.00),
        (3, 189.00),
        (4, 890.00),
        (5, 649.00),
        (6, 989.00),
        (7, 5390.00),
        (8, 7190.00);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Товары)
BEGIN
    INSERT INTO dbo.Товары (ID_Товара, Назнвание, Количество, Цена, Категория, ID_Категории, ID_Карточки) VALUES
        (1, N'Розетка Legrand Valena Life', 120, 349.00, N'Электроустановочные изделия', 1, 1),
        (2, N'Выключатель Schneider Electric', 85, 429.00, N'Электроустановочные изделия', 1, 2),
        (3, N'Кабель ВВГнг 3×2,5', 640, 189.00, N'Кабель и провод', 2, 3),
        (4, N'Автомат ABB S201 C16', 54, 890.00, N'Защитная автоматика', 3, 4),
        (5, N'Светильник LED Feron 12 Вт', 39, 649.00, N'Освещение', 4, 5),
        (6, N'Удлинитель Pilot 5 гнёзд', 27, 989.00, N'Электроустановочные изделия', 1, 6),
        (7, N'Стабилизатор Ресанта ACH-1000', 8, 5390.00, N'Защитная автоматика', 3, 7),
        (8, N'Мультиметр UNI-T UT139C', 12, 7190.00, N'Измерительные приборы', 5, 8);
END
GO
