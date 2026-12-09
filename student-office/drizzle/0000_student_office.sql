CREATE TABLE users (id TEXT PRIMARY KEY NOT NULL, email TEXT NOT NULL, name TEXT NOT NULL, role TEXT NOT NULL DEFAULT 'student' CHECK(role IN ('student','staff')), profile TEXT NOT NULL DEFAULT '{}', created_at TEXT NOT NULL);
--> statement-breakpoint
CREATE TABLE applications (id TEXT PRIMARY KEY NOT NULL, owner_id TEXT NOT NULL REFERENCES users(id), number TEXT NOT NULL UNIQUE, status TEXT NOT NULL CHECK(status IN ('new','review','approved','rejected','completed')), payload TEXT NOT NULL, version INTEGER NOT NULL DEFAULT 1, last_event TEXT NOT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL);
--> statement-breakpoint
CREATE INDEX applications_owner ON applications(owner_id, created_at);
--> statement-breakpoint
CREATE TABLE reviews (application_id TEXT PRIMARY KEY NOT NULL REFERENCES applications(id), reviewer_id TEXT NOT NULL REFERENCES users(id), payload TEXT NOT NULL, updated_at TEXT NOT NULL);
--> statement-breakpoint
CREATE TABLE orders (id TEXT PRIMARY KEY NOT NULL, application_id TEXT NOT NULL UNIQUE REFERENCES applications(id), number TEXT NOT NULL UNIQUE, payload TEXT NOT NULL, issued_by TEXT NOT NULL REFERENCES users(id), created_at TEXT NOT NULL);
--> statement-breakpoint
CREATE TABLE audit_events (id TEXT PRIMARY KEY NOT NULL, application_id TEXT REFERENCES applications(id), user_id TEXT NOT NULL REFERENCES users(id), action TEXT NOT NULL, created_at TEXT NOT NULL);
--> statement-breakpoint
CREATE TABLE owner_setup (id INTEGER PRIMARY KEY CHECK(id=1), user_id TEXT NOT NULL REFERENCES users(id), claimed_at TEXT NOT NULL);
