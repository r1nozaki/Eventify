# Eventify

Система організації заходів: ASP.NET Core 8, PostgreSQL, Next.js та окреме аналітичне сховище.

```sh
docker compose up --build -d
```

Клієнт: http://localhost:3000. API: http://localhost:8080.

Інструкція міграції, призначення першого адміністратора, організаторів, обліку відвідування, аналітики та перевірок: [docs/IMPLEMENTATION.md](docs/IMPLEMENTATION.md).

SQL операційної БД: [database/operational.sql](database/operational.sql).
SQL аналітики: [database/analytics-examples.sql](database/analytics-examples.sql).
Параметри оформлення майбутньої курсової: [docs/REPORT-FORMATTING.md](docs/REPORT-FORMATTING.md).
