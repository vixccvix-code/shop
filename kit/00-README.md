# Spec Kit — متجر إلكتروني (صيدلية / عناية وجمال) بنمط نهدي أونلاين

> مرجع الشكل: nahdionline.com/ar-sa (واجهة المتجر) + لوحة تحكم بنمط Panacea (واجهة الأدمن).
> الهدف: متجر عام، مخزون واحد، **بدون بوابة دفع**، ولوحة أدمن تتحكم في كل شيء (بانرز، منتجات، أسعار، أقسام، طلبات).

## ترتيب القراءة (وبنفس الترتيب يتنفذ)

| # | الملف | المحتوى |
|---|-------|---------|
| 01 | `01-constitution.md` | المبادئ والقرارات التقنية الثابتة (Stack, قواعد الكود, ما هو خارج النطاق) |
| 02 | `02-spec.md` | المتطلبات الوظيفية، قصص المستخدم، معايير القبول |
| 03 | `03-design-system.md` | **السيستم ديزاين** — Tokens + Components + قواعد التوسّع |
| 04 | `04-ui-storefront.md` | وصف تفصيلي لكل صفحة في المتجر (RTL) |
| 05 | `05-ui-admin.md` | وصف تفصيلي لكل شاشة في لوحة الأدمن |
| 06 | `06-architecture.md` | هيكل المشروع: frontend / backend / database / api |
| 07 | `07-data-model.sql` | سكيما PostgreSQL كاملة |
| 08 | `08-api-contract.md` | كل الـ endpoints وشكل الـ request/response |
| 09 | `09-plan.md` | خطة التنفيذ على مراحل |
| 10 | `10-tasks.md` | تاسكات قابلة للتنفيذ ومرتّبة بالأولوية |

## ملخص القرارات

- **Backend:** ASP.NET Core (.NET 10 LTS) Web API — Clean Architecture
- **Database:** PostgreSQL 17 + EF Core (Npgsql) + Migrations
- **Frontend:** Next.js (App Router) + TypeScript + Tailwind CSS + shadcn/ui — تطبيقين: `storefront` و `admin`
- **API:** REST + OpenAPI (Swagger) + JWT
- **Payment:** لا يوجد — الدفع عند الاستلام (COD) فقط
- **Inventory:** مخزون واحد (رقم واحد لكل منتج، بدون فروع)
- **اللغة:** عربي RTL أساسي + إنجليزي اختياري (جاهز من البداية)

## طريقة الاستخدام مع Claude Code / أي Agent

1. ضع الملفات في `/specs` داخل الريبو.
2. قل للـ Agent: «اقرأ `/specs` كامل وابدأ بـ `10-tasks.md` تاسك تاسك، ولا تخرج عن `01-constitution.md` و `03-design-system.md`».
3. أي تغيير في الشكل يتعدّل في `03-design-system.md` أولًا ثم ينعكس في الكود (tokens).
