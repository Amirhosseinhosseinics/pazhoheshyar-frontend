const STORAGE_KEY = 'pazhoheshyar_db_v2';
const SESSION_KEY = 'pazhoheshyar_session_v2';

// داده پشتیبان هم‌ساختار با data/mock-data.json برای اجرای بدون خطا در هر حالت
const FALLBACK_DATA = {
  users: [
    { id: 1, fullName: "امیرحسین حسینی", email: "amir@pazhoheshyar.ir", password: "Pass@1234", role: "Researcher", isActive: true, createdAt: "2026-10-05T10:00:00Z" },
    { id: 2, fullName: "دکتر سارا محمدی", email: "mohammadi@qut.ac.ir", password: "Pass@1234", role: "Researcher", isActive: true, createdAt: "2026-10-08T14:30:00Z" },
    { id: 3, fullName: "مهدی رضایی", email: "mehdi@pazhoheshyar.ir", password: "Pass@1234", role: "Researcher", isActive: true, createdAt: "2026-10-12T09:15:00Z" },
    { id: 4, fullName: "مدیر سیستم (ادمین)", email: "admin@pazhoheshyar.ir", password: "Admin@1234", role: "Admin", isActive: true, createdAt: "2026-10-01T08:00:00Z" }
  ],
  categories: [
    { id: 1, title: "هوش مصنوعی و یادگیری ماشین", description: "مقالات مرتبط با الگوریتم‌های یادگیری ماشین، یادگیری عمیق و داده‌کاوی" },
    { id: 2, title: "مهندسی و طراحی وب", description: "معماری سامانه‌های تحت وب، امنیت وب و رابط کاربری" },
    { id: 3, title: "امنیت شبکه و رمزنگاری", description: "تشخیص نفوذ، تقلب‌های مالی و امنیت زیرساخت‌های اطلاعاتی" }
  ],
  articles: [
    { id: 101, ownerUserId: 1, categoryId: 1, title: "XGBoost: A Scalable Tree Boosting System", authors: "Tianqi Chen, Carlos Guestrin", publishYear: 2016, doi: "10.1145/2939672.2939785", filePathOrUrl: "uploads/articles/xgboost_2016.pdf", fileName: "xgboost_2016.pdf", fileSizeBytes: 2450000, ownerReadingStatus: "Completed", createdAt: "2026-11-02T11:20:00Z" },
    { id: 102, ownerUserId: 1, categoryId: 3, title: "Financial Fraud Detection Using Machine Learning in FinTech", authors: "Hari Prasad Josyula", publishYear: 2024, doi: "10.1109/FINTECH.2024.8821", filePathOrUrl: "uploads/articles/fintech_fraud_2024.pdf", fileName: "fintech_fraud_2024.pdf", fileSizeBytes: 1840000, ownerReadingStatus: "Reading", createdAt: "2026-11-10T16:45:00Z" },
    { id: 103, ownerUserId: 3, categoryId: 2, title: "Modern Web Architecture Patterns with ASP.NET Core", authors: "Reza Karimi, Ali Naderi", publishYear: 2025, doi: "10.1016/j.jss.2025.111902", filePathOrUrl: "https://doi.org/10.1016/j.jss.2025.111902", fileName: null, fileSizeBytes: 0, ownerReadingStatus: "ToRead", createdAt: "2026-11-18T08:10:00Z" }
  ],
  summaries: [
    { id: 201, articleId: 101, content: "در این مقاله الگوریتم تقویت گرادیان مقیاس‌پذیر (XGBoost) معرفی شده که با استفاده از منظم‌سازی L1/L2، مدیریت خودکار داده‌های گمشده و ساختار بلاک‌های فشرده برای پردازش موازی، دقت و سرعت بالایی در داده‌های جدولی ایجاد می‌کند.", attachmentFileName: "xgboost_notes_diagram.pdf", attachmentFilePath: "uploads/attachments/xgboost_notes_diagram.pdf", attachmentFileType: "pdf", attachmentSizeBytes: 620000, updatedAt: "2026-11-05T19:00:00Z" },
    { id: 202, articleId: 102, content: "بررسی روش‌های مهندسی ویژگی مبتنی بر پنجره‌های زمانی (۱ ساعته، ۲۴ ساعته و ۱۶۸ ساعته) برای کشف تراکنش‌های مشکوک در سامانه‌های پرداخت آنلاین.", attachmentFileName: null, attachmentFilePath: null, attachmentFileType: null, attachmentSizeBytes: 0, updatedAt: "2026-11-12T12:30:00Z" }
  ],
  articleShares: [
    { id: 301, articleId: 101, recipientId: 2, recipientReadingStatus: "Reading", sharedAt: "2026-11-06T09:00:00Z" },
    { id: 302, articleId: 102, recipientId: 3, recipientReadingStatus: "ToRead", sharedAt: "2026-11-14T15:20:00Z" },
    { id: 303, articleId: 103, recipientId: 1, recipientReadingStatus: "Reading", sharedAt: "2026-11-20T10:15:00Z" }
  ],
  personalNotes: [
    { id: 401, articleId: 101, userId: 1, privateText: "یادداشت محرمانه من: فرمول محاسبه Gain در بخش ۲.۲ مقاله برای پیاده‌سازی در پروژه درس یادگیری ماشین بسیار کلیدی است.", createdAt: "2026-11-04T21:10:00Z", updatedAt: "2026-11-04T21:10:00Z" },
    { id: 402, articleId: 101, userId: 2, privateText: "یادداشت محرمانه استاد: از دانشجو بپرسم که پیچیدگی زمانی مرتب‌سازی ستونی در حالت داده‌های تنک را بررسی کرده است یا خیر.", createdAt: "2026-11-07T11:05:00Z", updatedAt: "2026-11-07T11:05:00Z" }
  ],
  comments: [
    { id: 501, articleId: 101, userId: 2, commentText: "خلاصه بسیار دقیق و جامعی نوشته‌اید. لطفاً نتایج بنچمارک این مقاله را با LightGBM هم مقایسه کنید.", targetSection: null, createdAt: "2026-11-07T11:15:00Z" },
    { id: 502, articleId: 101, userId: 1, commentText: "در این بخش نحوه پیدا کردن نقاط برش تقریبی (Weighted Quantile Sketch) توضیح داده شده است.", targetSection: "بخش ۳.۲ - صفحه ۴", createdAt: "2026-11-08T17:40:00Z" }
  ]
};

const PazhoheshyarStore = {
  async init() {
    if (!localStorage.getItem(STORAGE_KEY)) {
      try {
        const res = await fetch('data/mock-data.json');
        if (!res.ok) throw new Error('Fetch failed');
        const json = await res.json();
        localStorage.setItem(STORAGE_KEY, JSON.stringify(json));
      } catch (err) {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(FALLBACK_DATA));
      }
    }
  },

  getDB() {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? JSON.parse(raw) : JSON.parse(JSON.stringify(FALLBACK_DATA));
  },

  saveDB(db) {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(db));
  },

  async resetDemo() {
    localStorage.removeItem(STORAGE_KEY);
    localStorage.removeItem(SESSION_KEY);
    await this.init();
    window.location.href = 'index.html';
  },

  // --- احراز هویت و مدیریت نشست (FR-01, FR-02, FR-13) ---
  isStrongPassword(password) {
    if (!password || password.length < 8) return false;
    const specialCharRegex = /[!@#$%^&*()_+\-=\[\]{};':"\\|,.<>\/?`~]/;
    return specialCharRegex.test(password);
  },

  getCurrentUser() {
    const sessionRaw = localStorage.getItem(SESSION_KEY);
    if (!sessionRaw) return null;
    const sessionUser = JSON.parse(sessionRaw);
    const db = this.getDB();
    const freshUser = db.users.find(u => u.id === sessionUser.id);
    if (!freshUser || !freshUser.isActive) {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
    return freshUser;
  },

  register({ fullName, email, password }) {
    const db = this.getDB();
    const normalizedEmail = email.trim().toLowerCase();
    if (db.users.some(u => u.email.toLowerCase() === normalizedEmail)) {
      return { ok: false, message: 'این ایمیل قبلاً در سامانه ثبت شده است.' };
    }
    if (!this.isStrongPassword(password)) {
      return { ok: false, message: 'رمز عبور باید حداقل ۸ کاراکتر و شامل حداقل یک کاراکتر خاص (مانند @، #، $ یا !) باشد.' };
    }
    const newUser = {
      id: Date.now(),
      fullName: fullName.trim(),
      email: normalizedEmail,
      password,
      role: 'Researcher',
      isActive: true,
      createdAt: new Date().toISOString()
    };
    db.users.push(newUser);
    this.saveDB(db);
    localStorage.setItem(SESSION_KEY, JSON.stringify({ id: newUser.id }));
    return { ok: true, user: newUser };
  },

  login(email, password) {
    const db = this.getDB();
    const normalizedEmail = email.trim().toLowerCase();
    const user = db.users.find(u => u.email.toLowerCase() === normalizedEmail && u.password === password);
    if (!user) {
      return { ok: false, message: 'ایمیل یا رمز عبور نادرست است.' };
    }
    if (!user.isActive) {
      return { ok: false, message: 'حساب کاربری شما توسط مدیر سیستم مسدود شده است.' };
    }
    localStorage.setItem(SESSION_KEY, JSON.stringify({ id: user.id }));
    return { ok: true, user };
  },

  logout() {
    localStorage.removeItem(SESSION_KEY);
    window.location.href = 'index.html';
  },

  requireAuth(allowedRoles = []) {
    const user = this.getCurrentUser();
    if (!user) {
      window.location.href = 'index.html';
      return null;
    }
    if (allowedRoles.length > 0 && !allowedRoles.includes(user.role)) {
      window.location.href = user.role === 'Admin' ? 'admin.html' : 'dashboard.html';
      return null;
    }
    return user;
  },

  // --- دسته‌بندی‌ها (FR-14, BR-09) ---
  getCategories() {
    return this.getDB().categories;
  },

  addCategory(title, description) {
    const db = this.getDB();
    db.categories.push({
      id: Date.now(),
      title: title.trim(),
      description: description.trim()
    });
    this.saveDB(db);
    return { ok: true };
  },

  updateCategory(id, title, description) {
    const db = this.getDB();
    const cat = db.categories.find(c => c.id === Number(id));
    if (!cat) return { ok: false, message: 'دسته‌بندی یافت نشد.' };
    cat.title = title.trim();
    cat.description = description.trim();
    this.saveDB(db);
    return { ok: true };
  },

  deleteCategory(id) {
    const db = this.getDB();
    const hasArticles = db.articles.some(a => a.categoryId === Number(id));
    if (hasArticles) {
      return { ok: false, message: 'طبق قانون BR-09، دسته‌بندی دارای مقاله فعال قابل حذف نیست.' };
    }
    db.categories = db.categories.filter(c => c.id !== Number(id));
    this.saveDB(db);
    return { ok: true };
  },

  // --- مقالات (FR-03, FR-04, FR-05, BR-04, BR-07, BR-10) ---
  addArticle(ownerUserId, data) {
    const db = this.getDB();
    const doi = data.doi.trim();
    // قانون BR-07: یکتایی مرکب OwnerUserId + DOI
    if (doi && db.articles.some(a => a.ownerUserId === ownerUserId && a.doi.toLowerCase() === doi.toLowerCase())) {
      return { ok: false, message: 'طبق قانون BR-07، مقاله‌ای با این شناسه DOI قبلاً در کتابخانه شما ثبت شده است.' };
    }
    const newArticle = {
      id: Date.now(),
      ownerUserId,
      categoryId: Number(data.categoryId),
      title: data.title.trim(),
      authors: data.authors.trim(),
      publishYear: Number(data.publishYear),
      doi,
      filePathOrUrl: data.filePathOrUrl.trim() || 'uploads/articles/sample_paper.pdf',
      fileName: data.fileName || null,
      fileSizeBytes: data.fileSizeBytes || 0,
      ownerReadingStatus: 'ToRead', // قانون BR-10
      createdAt: new Date().toISOString()
    };
    db.articles.push(newArticle);
    this.saveDB(db);
    return { ok: true, article: newArticle };
  },

  updateArticle(articleId, ownerUserId, data) {
    const db = this.getDB();
    const article = db.articles.find(a => a.id === Number(articleId));
    if (!article || article.ownerUserId !== ownerUserId) {
      return { ok: false, message: 'فقط صاحب مقاله مجاز به ویرایش آن است.' };
    }
    const doi = data.doi.trim();
    if (doi && db.articles.some(a => a.id !== article.id && a.ownerUserId === ownerUserId && a.doi.toLowerCase() === doi.toLowerCase())) {
      return { ok: false, message: 'شناسه DOI تکراری در کتابخانه شما وجود دارد.' };
    }
    article.title = data.title.trim();
    article.authors = data.authors.trim();
    article.publishYear = Number(data.publishYear);
    article.doi = doi;
    article.categoryId = Number(data.categoryId);
    if (data.filePathOrUrl) article.filePathOrUrl = data.filePathOrUrl.trim();
    if (data.fileName !== undefined) article.fileName = data.fileName;
    if (data.fileSizeBytes !== undefined) article.fileSizeBytes = data.fileSizeBytes;
    this.saveDB(db);
    return { ok: true };
  },

  deleteArticle(articleId, currentUser) {
    const db = this.getDB();
    const id = Number(articleId);
    const article = db.articles.find(a => a.id === id);
    if (!article) return { ok: false, message: 'مقاله یافت نشد.' };
    if (article.ownerUserId !== currentUser.id && currentUser.role !== 'Admin') {
      return { ok: false, message: 'شما مجوز حذف این مقاله را ندارید.' };
    }
    // قانون BR-04: حذف آبشاری (Cascade Delete)
    db.articles = db.articles.filter(a => a.id !== id);
    db.summaries = db.summaries.filter(s => s.articleId !== id);
    db.articleShares = db.articleShares.filter(sh => sh.articleId !== id);
    db.personalNotes = db.personalNotes.filter(n => n.articleId !== id);
    db.comments = db.comments.filter(c => c.articleId !== id);
    this.saveDB(db);
    return { ok: true };
  },

  updateOwnerReadingStatus(articleId, ownerUserId, status) {
    const db = this.getDB();
    const article = db.articles.find(a => a.id === Number(articleId));
    if (!article || article.ownerUserId !== ownerUserId) return { ok: false };
    article.ownerReadingStatus = status;
    this.saveDB(db);
    return { ok: true };
  },

  // --- خلاصه و ضمیمه (FR-07, BR-03, BR-09) ---
  saveSummary(articleId, ownerUserId, content, attachmentData = null) {
    const db = this.getDB();
    const id = Number(articleId);
    const article = db.articles.find(a => a.id === id);
    if (!article || article.ownerUserId !== ownerUserId) {
      return { ok: false, message: 'فقط صاحب مقاله مجاز به ثبت یا ویرایش خلاصه است.' };
    }
    let summary = db.summaries.find(s => s.articleId === id);
    if (!summary) {
      summary = {
        id: Date.now(),
        articleId: id,
        content: content.trim(),
        attachmentFileName: attachmentData ? attachmentData.fileName : null,
        attachmentFilePath: attachmentData ? `uploads/attachments/${attachmentData.fileName}` : null,
        attachmentFileType: attachmentData ? attachmentData.fileType : null,
        attachmentSizeBytes: attachmentData ? attachmentData.fileSizeBytes : 0,
        updatedAt: new Date().toISOString()
      };
      db.summaries.push(summary);
    } else {
      summary.content = content.trim();
      if (attachmentData) {
        summary.attachmentFileName = attachmentData.fileName;
        summary.attachmentFilePath = `uploads/attachments/${attachmentData.fileName}`;
        summary.attachmentFileType = attachmentData.fileType;
        summary.attachmentSizeBytes = attachmentData.fileSizeBytes;
      }
      summary.updatedAt = new Date().toISOString();
    }
    this.saveDB(db);
    return { ok: true };
  },

  // --- یادداشت شخصی محرمانه (FR-08, BR-02) ---
  getMyPersonalNotes(articleId, userId) {
    const db = this.getDB();
    return db.personalNotes.filter(n => n.articleId === Number(articleId) && n.userId === userId);
  },

  addPersonalNote(articleId, userId, privateText) {
    const db = this.getDB();
    db.personalNotes.push({
      id: Date.now(),
      articleId: Number(articleId),
      userId,
      privateText: privateText.trim(),
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString()
    });
    this.saveDB(db);
    return { ok: true };
  },

  updatePersonalNote(noteId, userId, privateText) {
    const db = this.getDB();
    const note = db.personalNotes.find(n => n.id === Number(noteId) && n.userId === userId);
    if (!note) return { ok: false };
    note.privateText = privateText.trim();
    note.updatedAt = new Date().toISOString();
    this.saveDB(db);
    return { ok: true };
  },

  deletePersonalNote(noteId, userId) {
    const db = this.getDB();
    db.personalNotes = db.personalNotes.filter(n => !(n.id === Number(noteId) && n.userId === userId));
    this.saveDB(db);
    return { ok: true };
  },

  // --- اشتراک‌گذاری (FR-09, FR-10, BR-05, BR-06, BR-08) ---
  shareArticle(articleId, ownerUserId, targetEmail) {
    const db = this.getDB();
    const id = Number(articleId);
    const article = db.articles.find(a => a.id === id);
    if (!article || article.ownerUserId !== ownerUserId) {
      return { ok: false, message: 'فقط صاحب مقاله می‌تواند آن را به اشتراک بگذارد.' };
    }
    const targetUser = db.users.find(u => u.email.toLowerCase() === targetEmail.trim().toLowerCase() && u.role === 'Researcher');
    if (!targetUser) {
      return { ok: false, message: 'پژوهشگری با این ایمیل در سامانه یافت نشد.' };
    }
    if (!targetUser.isActive) {
      return { ok: false, message: 'حساب کاربر مقصد مسدود است.' };
    }
    // قانون BR-08
    if (targetUser.id === ownerUserId) {
      return { ok: false, message: 'طبق قانون BR-08، اشتراک‌گذاری مقاله با خودتان مجاز نیست.' };
    }
    if (db.articleShares.some(s => s.articleId === id && s.recipientId === targetUser.id)) {
      return { ok: false, message: 'این مقاله هم‌اکنون با این کاربر به اشتراک گذاشته شده است.' };
    }
    db.articleShares.push({
      id: Date.now(),
      articleId: id,
      recipientId: targetUser.id,
      recipientReadingStatus: 'ToRead', // قانون BR-06 و BR-10
      sharedAt: new Date().toISOString()
    });
    this.saveDB(db);
    return { ok: true, message: `مقاله با ${targetUser.fullName} به اشتراک گذاشته شد.` };
  },

  revokeShare(shareId, ownerUserId) {
    const db = this.getDB();
    const share = db.articleShares.find(s => s.id === Number(shareId));
    if (!share) return { ok: false };
    const article = db.articles.find(a => a.id === share.articleId);
    if (!article || article.ownerUserId !== ownerUserId) return { ok: false };
    // قانون BR-05: لغو اشتراک و حذف یادداشت شخصی گیرنده روی این مقاله
    db.personalNotes = db.personalNotes.filter(n => !(n.articleId === share.articleId && n.userId === share.recipientId));
    db.articleShares = db.articleShares.filter(s => s.id !== share.id);
    this.saveDB(db);
    return { ok: true };
  },

  updateRecipientReadingStatus(shareId, recipientId, status) {
    const db = this.getDB();
    const share = db.articleShares.find(s => s.id === Number(shareId) && s.recipientId === recipientId);
    if (!share) return { ok: false };
    share.recipientReadingStatus = status;
    this.saveDB(db);
    return { ok: true };
  },

  // --- نظرات (FR-11, FR-12, BR-09) ---
  addComment(articleId, userId, commentText, targetSection = null) {
    const db = this.getDB();
    db.comments.push({
      id: Date.now(),
      articleId: Number(articleId),
      userId,
      commentText: commentText.trim(),
      targetSection: targetSection && targetSection.trim() ? targetSection.trim() : null,
      createdAt: new Date().toISOString()
    });
    this.saveDB(db);
    return { ok: true };
  },

  updateComment(commentId, userId, commentText) {
    const db = this.getDB();
    const comment = db.comments.find(c => c.id === Number(commentId) && c.userId === userId);
    if (!comment) return { ok: false, message: 'فقط نویسنده نظر مجاز به ویرایش آن است.' };
    comment.commentText = commentText.trim();
    this.saveDB(db);
    return { ok: true };
  },

  deleteComment(commentId, currentUser) {
    const db = this.getDB();
    const comment = db.comments.find(c => c.id === Number(commentId));
    if (!comment) return { ok: false };
    const article = db.articles.find(a => a.id === comment.articleId);
    const isOwner = article && article.ownerUserId === currentUser.id;
    if (comment.userId !== currentUser.id && !isOwner && currentUser.role !== 'Admin') {
      return { ok: false, message: 'شما مجوز حذف این نظر را ندارید.' };
    }
    db.comments = db.comments.filter(c => c.id !== comment.id);
    this.saveDB(db);
    return { ok: true };
  },

  // --- ابزارهای کمکی نمایش و ناوبری مشترک (بخش ۲.۲ و ۳.۲ دستورالعمل فاز دوم) ---
  getStatusLabel(status) {
    const map = {
      ToRead: 'در صف مطالعه',
      Reading: 'در حال مطالعه',
      Completed: 'تمام شده'
    };
    return map[status] || status;
  },

  renderLayout(activePage) {
    const user = this.getCurrentUser();
    const navContainer = document.getElementById('app-navbar');
    const footerContainer = document.getElementById('app-footer');

    if (navContainer) {
      let navLinks = '';
      if (user) {
        if (user.role === 'Researcher') {
          navLinks = `
            <li class="nav-item">
              <a class="nav-link px-3 ${activePage === 'dashboard' ? 'active' : ''}" href="dashboard.html">
                <i class="bi bi-journal-bookmark me-1"></i>داشبورد مقالات من
              </a>
            </li>
            <li class="nav-item">
              <a class="nav-link px-3 ${activePage === 'shared' ? 'active' : ''}" href="shared-articles.html">
                <i class="bi bi-people me-1"></i>مقالات اشتراکی با من
              </a>
            </li>
          `;
        } else if (user.role === 'Admin') {
          navLinks = `
            <li class="nav-item">
              <a class="nav-link px-3 ${activePage === 'admin' ? 'active' : ''}" href="admin.html">
                <i class="bi bi-speedometer2 me-1"></i>پنل مدیریت و گزارش‌ها
              </a>
            </li>
          `;
        }
      }

      navContainer.innerHTML = `
        <nav class="navbar navbar-expand-lg navbar-dark bg-primary shadow-sm">
          <div class="container">
            <a class="navbar-brand d-flex align-items-center gap-2" href="${user ? (user.role === 'Admin' ? 'admin.html' : 'dashboard.html') : 'index.html'}">
              <i class="bi bi-book-half fs-4"></i>
              <span>پژوهشیار</span>
            </a>
            <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#mainNav">
              <span class="navbar-toggler-icon"></span>
            </button>
            <div class="collapse navbar-collapse" id="mainNav">
              <ul class="navbar-nav me-auto mb-2 mb-lg-0 gap-1">
                ${navLinks}
              </ul>
              <div class="d-flex align-items-center gap-2">
                ${user ? `
                  <span class="badge bg-light text-primary py-2 px-3">
                    <i class="bi bi-person-circle me-1"></i>${user.fullName} (${user.role === 'Admin' ? 'مدیر سیستم' : 'پژوهشگر'})
                  </span>
                  <button class="btn btn-outline-light btn-sm" onclick="PazhoheshyarStore.logout()">
                    <i class="bi bi-box-arrow-right me-1"></i>خروج
                  </button>
                ` : `
                  <span class="text-white-50 small">سامانه مطالعه، خلاصه‌نویسی و ارزیابی مقالات علمی</span>
                `}
              </div>
            </div>
          </div>
        </nav>
      `;
    }

    if (footerContainer) {
      footerContainer.innerHTML = `
        <footer class="py-3 mt-5">
          <div class="container d-flex flex-column flex-md-row justify-content-between align-items-center gap-2">
            <div>پروژه درس طراحی وب - سامانه مدیریت و مطالعه مقالات علمی (پژوهشیار)</div>
            <div class="d-flex align-items-center gap-3">
              <span class="text-secondary small">نسخه رابط کاربری (فاز دوم)</span>
              <button class="btn btn-outline-warning btn-sm py-0 px-2" onclick="PazhoheshyarStore.resetDemo()">
                بازنشانی داده‌های نمونه (JSON)
              </button>
            </div>
          </div>
        </footer>
      `;
    }
  }
};