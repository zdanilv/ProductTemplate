CREATE TABLE units
(
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE,
    short_name  TEXT NOT NULL UNIQUE,
    is_active   INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1))
);

CREATE TABLE categories
(
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE,
    is_active   INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1))
);

CREATE TABLE items
(
    id            INTEGER PRIMARY KEY AUTOINCREMENT,
    article       TEXT NOT NULL UNIQUE,
    name          TEXT NOT NULL,
    category_id   INTEGER NOT NULL,
    unit_id       INTEGER NOT NULL,
    is_active     INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at    TEXT NOT NULL,
    FOREIGN KEY (category_id) REFERENCES categories (id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    FOREIGN KEY (unit_id) REFERENCES units (id) ON DELETE RESTRICT ON UPDATE RESTRICT
);

CREATE TABLE receipts
(
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    item_id           INTEGER NOT NULL,
    quantity          NUMERIC NOT NULL CHECK (quantity > 0),
    price             NUMERIC NOT NULL DEFAULT 0 CHECK (price >= 0),
    operation_date    TEXT NOT NULL,
    document_number   TEXT UNIQUE,
    note              TEXT,
    created_at        TEXT NOT NULL,
    FOREIGN KEY (item_id) REFERENCES items (id) ON DELETE RESTRICT ON UPDATE RESTRICT
);

CREATE TABLE issues
(
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    item_id           INTEGER NOT NULL,
    quantity          NUMERIC NOT NULL CHECK (quantity > 0),
    operation_date    TEXT NOT NULL,
    document_number   TEXT UNIQUE,
    note              TEXT,
    created_at        TEXT NOT NULL,
    FOREIGN KEY (item_id) REFERENCES items (id) ON DELETE RESTRICT ON UPDATE RESTRICT
);

CREATE INDEX ix_items_name ON items (name);
CREATE INDEX ix_items_category_id ON items (category_id);
CREATE INDEX ix_items_unit_id ON items (unit_id);
CREATE INDEX ix_receipts_item_id ON receipts (item_id);
CREATE INDEX ix_receipts_operation_date ON receipts (operation_date);
CREATE INDEX ix_issues_item_id ON issues (item_id);
CREATE INDEX ix_issues_operation_date ON issues (operation_date);

CREATE VIEW current_stock AS
SELECT
    i.id AS item_id,
    i.article,
    i.name AS item_name,
    c.name AS category_name,
    u.short_name AS unit_name,
    ROUND(COALESCE(r.total_receipt, 0), 3) AS total_receipt,
    ROUND(COALESCE(s.total_issue, 0), 3) AS total_issue,
    ROUND(COALESCE(r.total_receipt, 0) - COALESCE(s.total_issue, 0), 3) AS current_quantity
FROM items i
JOIN categories c ON c.id = i.category_id
JOIN units u ON u.id = i.unit_id
LEFT JOIN (SELECT item_id, SUM(quantity) AS total_receipt FROM receipts GROUP BY item_id) r ON r.item_id = i.id
LEFT JOIN (SELECT item_id, SUM(quantity) AS total_issue FROM issues GROUP BY item_id) s ON s.item_id = i.id;
