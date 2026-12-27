(() => {
    const emailRegex = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
    const doiRegex = /^10\.\d{4,9}\/[-._;()/:A-Za-z0-9]+$/;
    const specialCharRegex = /[^a-zA-Z0-9\s]/;
    const maxFileBytes = 20 * 1024 * 1024;
    const allowedExt = [".pdf", ".docx"];

    function setFieldError(input, message) {
        if (!input) return;
        const feedback = input.parentElement?.querySelector(".invalid-feedback");
        if (message) {
            input.classList.add("is-invalid");
            if (feedback) feedback.textContent = message;
        } else {
            input.classList.remove("is-invalid");
            if (feedback) feedback.textContent = "";
        }
    }

    function clearFormErrors(form) {
        form.querySelectorAll(".is-invalid").forEach(el => el.classList.remove("is-invalid"));
        form.querySelectorAll(".invalid-feedback").forEach(el => { el.textContent = ""; });
    }

    function isValidHttpUrl(value) {
        try {
            const url = new URL(value);
            return url.protocol === "http:" || url.protocol === "https:";
        } catch {
            return false;
        }
    }

    function validateFile(fileInput, requiredMessage) {
        const file = fileInput?.files?.[0];
        if (!file) {
            return requiredMessage || "";
        }
        const lowerName = file.name.toLowerCase();
        const validExt = allowedExt.some(ext => lowerName.endsWith(ext));
        if (!validExt) {
            return "فقط فایل‌های با پسوند .pdf یا .docx مجاز هستند.";
        }
        if (file.size <= 0) {
            return "فایل انتخاب‌شده خالی است.";
        }
        if (file.size > maxFileBytes) {
            return "حجم فایل نباید بیشتر از ۲۰ مگابایت باشد.";
        }
        return "";
    }

    document.addEventListener("DOMContentLoaded", () => {
        // تغییر خودکار وضعیت مطالعه با انتخاب منوی کشویی
        document.querySelectorAll(".js-auto-submit").forEach(select => {
            select.addEventListener("change", () => select.form?.submit());
        });

        // تایید حذف / بازنشانی
        document.querySelectorAll(".js-confirm-form").forEach(form => {
            form.addEventListener("submit", e => {
                const msg = form.dataset.confirm || "آیا از انجام این عملیات مطمئن هستید؟";
                if (!window.confirm(msg)) {
                    e.preventDefault();
                }
            });
        });

        // پرکردن سریع فرم ورود با حساب‌های نمونه
        document.querySelectorAll(".js-demo-fill").forEach(btn => {
            btn.addEventListener("click", () => {
                const loginTabBtn = document.getElementById("login-tab");
                if (loginTabBtn) {
                    bootstrap.Tab.getOrCreateInstance(loginTabBtn).show();
                }
                const emailInput = document.getElementById("loginEmail");
                const passInput = document.getElementById("loginPassword");
                if (emailInput) emailInput.value = btn.dataset.email || "";
                if (passInput) passInput.value = btn.dataset.password || "";
                const form = document.getElementById("loginForm");
                if (form) clearFormErrors(form);
            });
        });

        // اعتبارسنجی سمت کلاینت فرم ورود
        const loginForm = document.getElementById("loginForm");
        if (loginForm) {
            loginForm.addEventListener("submit", e => {
                clearFormErrors(loginForm);
                let ok = true;
                const email = document.getElementById("loginEmail");
                const pass = document.getElementById("loginPassword");
                if (!emailRegex.test((email.value || "").trim())) {
                    setFieldError(email, "فرمت ایمیل نامعتبر است.");
                    ok = false;
                }
                if (!pass.value) {
                    setFieldError(pass, "رمز عبور الزامی است.");
                    ok = false;
                }
                if (!ok) e.preventDefault();
            });
        }

        // اعتبارسنجی سمت کلاینت فرم ثبت‌نام
        const registerForm = document.getElementById("registerForm");
        if (registerForm) {
            registerForm.addEventListener("submit", e => {
                clearFormErrors(registerForm);
                let ok = true;
                const name = document.getElementById("regFullName");
                const email = document.getElementById("regEmail");
                const pass = document.getElementById("regPassword");
                if ((name.value || "").trim().length < 3) {
                    setFieldError(name, "نام و نام خانوادگی باید حداقل ۳ کاراکتر باشد.");
                    ok = false;
                }
                if (!emailRegex.test((email.value || "").trim())) {
                    setFieldError(email, "فرمت ایمیل نامعتبر است.");
                    ok = false;
                }
                if ((pass.value || "").length < 8 || !specialCharRegex.test(pass.value || "")) {
                    setFieldError(pass, "رمز عبور باید حداقل ۸ کاراکتر و شامل یک کاراکتر خاص باشد.");
                    ok = false;
                }
                if (!ok) e.preventDefault();
            });
        }

        // مدیریت مودال افزودن / ویرایش مقاله و اعتبارسنجی سمت کلاینت
        const modalEl = document.getElementById("articleModal");
        const articleForm = document.getElementById("articleForm");
        if (modalEl && articleForm) {
            const modalInstance = bootstrap.Modal.getOrCreateInstance(modalEl);
            const titleLabel = document.getElementById("articleModalLabel");
            const serverErrors = document.getElementById("modalServerErrors");
            const existingHint = document.getElementById("existingFileHint");
            const existingNameText = document.getElementById("existingFileNameText");
            const createUrl = modalEl.dataset.createUrl || "/Articles/Create";
            const editBaseUrl = modalEl.dataset.editBaseUrl || "/Articles/Edit";
            let isEditMode = articleForm.action.includes("/Edit/");

            const btnAdd = document.getElementById("btnAddArticle");
            if (btnAdd) {
                btnAdd.addEventListener("click", () => {
                    isEditMode = false;
                    clearFormErrors(articleForm);
                    serverErrors?.classList.add("d-none");
                    articleForm.reset();
                    articleForm.action = createUrl;
                    document.getElementById("articlePublishYear").value = new Date().getFullYear();
                    titleLabel.textContent = "افزودن مقاله جدید";
                    existingHint?.classList.add("d-none");
                    existingNameText.textContent = "";
                    modalInstance.show();
                });
            }

            document.querySelectorAll(".js-edit-article").forEach(btn => {
                btn.addEventListener("click", () => {
                    isEditMode = true;
                    clearFormErrors(articleForm);
                    serverErrors?.classList.add("d-none");
                    articleForm.action = `${editBaseUrl}/${btn.dataset.id}`;
                    titleLabel.textContent = "ویرایش مشخصات مقاله";
                    document.getElementById("articleTitle").value = btn.dataset.title || "";
                    document.getElementById("articleAuthors").value = btn.dataset.authors || "";
                    document.getElementById("articlePublishYear").value = btn.dataset.year || "";
                    document.getElementById("articleCategoryId").value = btn.dataset.categoryId || "";
                    document.getElementById("articleDoi").value = btn.dataset.doi || "";
                    document.getElementById("articleExternalUrl").value = btn.dataset.externalUrl || "";
                    document.getElementById("articleFile").value = "";

                    const fileName = btn.dataset.fileName || "";
                    if (fileName) {
                        existingNameText.textContent = fileName;
                        existingHint?.classList.remove("d-none");
                    } else {
                        existingNameText.textContent = "";
                        existingHint?.classList.add("d-none");
                    }
                    modalInstance.show();
                });
            });

            if (modalEl.dataset.autoOpen === "true") {
                modalInstance.show();
            }

            articleForm.addEventListener("submit", e => {
                clearFormErrors(articleForm);
                let ok = true;
                const title = document.getElementById("articleTitle");
                const authors = document.getElementById("articleAuthors");
                const year = document.getElementById("articlePublishYear");
                const category = document.getElementById("articleCategoryId");
                const doi = document.getElementById("articleDoi");
                const file = document.getElementById("articleFile");
                const url = document.getElementById("articleExternalUrl");

                const maxYear = new Date().getFullYear() + 1;
                const yearNum = Number(year.value);

                if ((title.value || "").trim().length < 3) {
                    setFieldError(title, "عنوان مقاله باید حداقل ۳ کاراکتر باشد.");
                    ok = false;
                }
                if ((authors.value || "").trim().length < 2) {
                    setFieldError(authors, "نام نویسندگان الزامی است.");
                    ok = false;
                }
                if (!Number.isInteger(yearNum) || yearNum < 1900 || yearNum > maxYear) {
                    setFieldError(year, `سال انتشار باید بین ۱۹۰۰ تا ${maxYear} باشد.`);
                    ok = false;
                }
                if (!category.value) {
                    setFieldError(category, "انتخاب دسته‌بندی الزامی است.");
                    ok = false;
                }
                const doiVal = (doi.value || "").trim();
                if (doiVal && !doiRegex.test(doiVal)) {
                    setFieldError(doi, "فرمت DOI نامعتبر است (مثال: 10.1145/2939672.2939785).");
                    ok = false;
                }

                const hasFile = (file.files?.length || 0) > 0;
                const urlVal = (url.value || "").trim();
                const hasExistingFile = (existingNameText.textContent || "").trim().length > 0;

                if (hasFile) {
                    const fileErr = validateFile(file);
                    if (fileErr) {
                        setFieldError(file, fileErr);
                        ok = false;
                    }
                } else if (urlVal) {
                    if (!isValidHttpUrl(urlVal)) {
                        setFieldError(url, "آدرس اینترنتی باید با http:// یا https:// شروع شود.");
                        ok = false;
                    }
                } else if (!isEditMode || !hasExistingFile) {
                    setFieldError(url, "انتخاب فایل مقاله یا وارد کردن لینک معتبر الزامی است.");
                    ok = false;
                }

                if (!ok) e.preventDefault();
            });
        }
    });
})();