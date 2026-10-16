# Taklifnoma — Production Runbook (Ishga tushirish qo'llanmasi)

Ushbu qo'llanma VPS serverida (`vmi2662466`, Contabo Ubuntu 24.04 LTS) Taklifnoma loyihasini dastlabki sozlash, birinchi marta ishga tushirish (deploy), kundalik parvarishlash, zaxiralash (backup) va tiklash (restore drill) jarayonlarini bosqichma-bosqich tushuntiradi.

> **Eslatma:** Ushbu barcha amallarni faqat **Oybekning o'zi** server terminalida bajaradi. Agentlar VPS'ga ulanmaydi.

---

## 1. Dastlabki bir martalik sozlash (One-time setup)

### 1.1 Repozitoriyni klonlash

Serverda loyiha uchun papka yarating va faqat o'qish huquqiga ega bo'lgan deploy key orqali klonlang:

```bash
mkdir -p /var/www/taklifnoma
cd /var/www/taklifnoma
git clone git@github.com:Oybek-M/Taklifnoma-code.git repo
cd repo
```

### 1.2 Muhit o'zgaruvchilarini sozlash (`.env.prod`)

Shablon fayldan nusxa oling va maxfiy kalitlarni to'ldiring:

```bash
cp deploy/.env.prod.example deploy/.env.prod
chmod 600 deploy/.env.prod
```

Kuchli parollar va kalitlarni generatsiya qilish:
```bash
# DB paroli va admin paroli uchun
openssl rand -base64 24

# Security:IpHashKey uchun (kamida 32 bayt)
openssl rand -base64 32
```

`deploy/.env.prod` faylini tahrirlang (`nano deploy/.env.prod`) va quyidagilarni o'rnating:
- `POSTGRES_PASSWORD`: generatsiya qilingan kuchli parol;
- `ConnectionStrings__Default`: `Password=` qismiga shu parolni yozing;
- `Seed__AdminPassword`: admin uchun kuchli parol (kamida 10 ta belgi va kamida 1 ta raqam);
- `Security__IpHashKey`: generatsiya qilingan 32+ baytli kalit;
- `Public__BaseUrl`: `https://taklif.2007.uz`;
- `Media__PublicBaseUrl`: `https://taklif.2007.uz/media`.

### 1.3 TLS sertifikatlari (Let's Encrypt / Certbot)

Ikkala domen (`taklif.2007.uz` va `app.taklif.2007.uz`) uchun bitta umumiy sertifikat oling:

```bash
certbot certonly --nginx -d taklif.2007.uz -d app.taklif.2007.uz
```
Sertifikat fayllari `/etc/letsencrypt/live/taklif.2007.uz/fullchain.pem` va `privkey.pem` manziliga saqlanadi.

### 1.4 Nginx konfiguratsiyasi

Nginx kesh zonasini va sayt konfiguratsiyasini serverga o'rnating:

```bash
# 1. Kesh konfiguratsiyasi (http {} ichiga kiradi)
cp deploy/nginx/taklifnoma-cache.conf /etc/nginx/conf.d/taklifnoma-cache.conf

# 2. Sayt konfiguratsiyasi
cp deploy/nginx/taklifnoma.conf /etc/nginx/sites-available/taklifnoma.conf
ln -s /etc/nginx/sites-available/taklifnoma.conf /etc/nginx/sites-enabled/

# 3. Kesh papkasi va Studio papkasini yaratish
mkdir -p /var/cache/nginx /var/www/taklifnoma/studio

# 4. Sintaksisni tekshirish va Nginx'ni qayta yuklash
nginx -t
systemctl reload nginx
```

---

## 2. Birinchi deploy va admin kirishi (First deploy)

### 2.1 Ishga tushirish skripti

Skriptlarga ijro huquqini bering va deploy skriptini ishga tushiring:

```bash
chmod +x deploy/scripts/*.sh
./deploy/scripts/deploy.sh
```

Skript quyidagi ketma-ketlikda ishlaydi:
1. `git pull --ff-only` (eng so'nggi kodni oladi);
2. `backup.sh` (mavjud bo'lsa zaxira nusxa oladi);
3. Hozirgi image'larni `:prev` tegi bilan saqlaydi (nosozlik bo'lsa tezda orqaga qaytish uchun);
4. `docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env.prod -p taklifnoma build` orqali image'larni quradi;
5. `docker compose ... run --rm api --migrate` orqali PostgreSQL migratsiyalarini qo'llaydi va dastlabki rollar hamda super-admin foydalanuvchisini yaratadi;
6. `docker compose ... up -d` orqali konteynerlarni fonda ishga tushiradi;
7. `http://127.0.0.1:5310/health/ready` orqali API tayyor bo'lishini kutadi (60s gacha);
8. Studio SPA'ni konteyner ichida qurib, `/var/www/taklifnoma/studio` papkasiga rsync qiladi;
9. `nginx -t && systemctl reload nginx`.

### 2.2 Tekshirish va birinchi admin kirishi

1. Brauzerda oching: `https://taklif.2007.uz` — mehmon sahifasi (public landing) ochilishi kerak.
2. Ochib ko'ring: `https://app.taklif.2007.uz` — Studio SPA ochilishi kerak.
3. `.env.prod` da belgilangan `Seed__AdminEmail` va `Seed__AdminPassword` bilan tizimga kiring.

### 2.3 Orqaga qaytish (Rollback)

Agar yangi versiyada muammo aniqlansa, oldingi versiyaga bir lahzada qaytish mumkin:

```bash
./deploy/scripts/deploy.sh --rollback
```

---

## 3. Zaxiralash va tiklash mashqi (Backup & Restore drill)

### 3.1 Avtomatik kunlik zaxiralash (Cron)

Har kecha soat 03:00 da avtomatik zaxira olish uchun `crontab -e` ga quyidagi qatorni qo'shing:

```cron
0 3 * * * /var/www/taklifnoma/repo/deploy/scripts/backup.sh >> /var/log/taklifnoma-backup.log 2>&1
```

Zaxiralar `/var/backups/taklifnoma/` papkasida saqlanadi:
- `db-YYYYmmdd-HHMM.dump` (PostgreSQL -Fc custom format);
- `media-YYYYmmdd-HHMM.tar.gz` (Media yuklamalari);
- 14 kundan oshgan fayllar avtomatik tozalanadi.

Qo'lda darhol zaxira olish:
```bash
./deploy/scripts/backup.sh
```

### 3.2 Tiklash mashqi (Restore drill)

To'ydan oldin va vaqti-vaqti bilan zaxira nusxaning butunligini tekshirish uchun:

```bash
./deploy/scripts/restore.sh /var/backups/taklifnoma/db-YYYYmmdd-HHMM.dump
```
Bu skript tirik bazaga ziyon yetkazmasdan, alohida `taklifnoma_restore_test` test bazasini yaratadi, ma'lumotlarni tiklaydi va jadvallardagi qatorlar sonini konsolga chiqaradi.

---

## 4. Xavfsizlik va nosozliklarni bartaraf etish (Troubleshooting)

### 4.1 Portlar va xavfsizlik chegaralari

- **Barcha portlar faqat `127.0.0.1` ga bog'langan:**
  - API: `127.0.0.1:5310`
  - Public SSR: `127.0.0.1:3310`
  - PostgreSQL porti tashqariga **umuman chiqarilmagan** (faqat Docker ichki tarmog'ida).
- **Docker va UFW bypass:** Docker standart holatda `0.0.0.0` ga port publish qilsa, UFW firewall qoidalarini chetlab o'tishi mumkin. Biz barcha portlarni faqat `127.0.0.1` ga bog'laganimiz uchun tashqaridan to'g'ridan-to'g'ri ulanish imkonsiz, faqat host'dagi Nginx proksi orqali o'tadi.
- **Watchtower:** Host'da ishlayotgan Watchtower konteynerlarni kutilmaganda yangilab yubormasligi uchun har bir servisga `com.centurylinklabs.watchtower.enable=false` label'i qo'yilgan.

### 4.2 Ichki tarmoq (`internal: true`) va tashqi ulanishlar

`docker-compose.prod.yml` dagi `internal` tarmog'iga `internal: true` berilgan. Bu degani:
- `db` va `api` internetga chiqish huquqiga ega emas (no outbound egress);
- `ffmpeg` orqali yuklangan media transkod qilinganda, u tashqaridagi hech qaysi tarmoqqa murojaat qila olmaydi.
- *Eslatma:* Agar keyinchalik Telegram orqali xabar yuborish (bot notifications) kerak bo'lsa, `api` servisi uchun tashqi tarmoq ruxsatini qayta ko'rib chiqish kerak bo'ladi.

### 4.3 Media fayllarni berish (Nginx alias vs proxy)

Standart holatda `deploy/nginx/taklifnoma.conf` fayli media fayllarni Docker volume papkasidan to'g'ridan-to'g'ri Nginx `alias` orqali tarqatadi:
`/var/lib/docker/volumes/taklifnoma_taklifnoma_media/_data/`.

Volume yo'lini aniqlash:
```bash
docker volume inspect taklifnoma_taklifnoma_media --format '{{ .Mountpoint }}'
```

Agar `/var/lib/docker/volumes` papkasining huquqlari sababli Nginx `403 Forbidden` bersa:
```bash
# Volume papkasiga www-data o'qish huquqini berish:
chmod 755 /var/lib/docker/volumes/taklifnoma_taklifnoma_media/_data
```
Yoki `deploy/nginx/taklifnoma.conf` da `location /media/` blokini API'ga proxy qilishga almashtiring:
```nginx
location /media/ {
    proxy_pass http://127.0.0.1:5310;
}
```

### 4.4 Konteyner loglarini ko'rish

Muammo yuzaga kelganda loglarni tekshirish:

```bash
# API loglari
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env.prod -p taklifnoma logs -f api

# Baza loglari
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env.prod -p taklifnoma logs -f db

# Public ilova loglari
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env.prod -p taklifnoma logs -f public
```
