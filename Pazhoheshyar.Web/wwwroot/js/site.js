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
        document.querySelectorAll(".js-auto-submit").forEach(select => {
            select.addEventListener("change", () => select.form?.submit());
        });

        document.querySelectorAll(".js-confirm-form").forEach(form => {
            form.addEventListener("submit", e => {
                const msg = form.dataset.confirm || "آیا از انجام این عملیات مطمئن هستید؟";
                if (!window.confirm(msg)) {
                    e.preventDefault();
                }
            });
        });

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

        // مودال افزودن / ویرایش مقاله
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

        // اعتبارسنجی فرم خلاصه علمی
        const summaryForm = document.getElementById("summaryForm");
        if (summaryForm) {
            summaryForm.addEventListener("submit", e => {
                clearFormErrors(summaryForm);
                let ok = true;
                const content = document.getElementById("summaryContent");
                const attachment = document.getElementById("summaryAttachment");
                if ((content.value || "").trim().length < 5) {
                    setFieldError(content, "متن خلاصه علمی باید حداقل ۵ کاراکتر باشد.");
                    ok = false;
                }
                if ((attachment?.files?.length || 0) > 0) {
                    const fileErr = validateFile(attachment);
                    if (fileErr) {
                        setFieldError(attachment, fileErr);
                        ok = false;
                    }
                }
                if (!ok) e.preventDefault();
            });
        }

        // اعتبارسنجی فرم اشتراک‌گذاری
        const shareForm = document.getElementById("shareForm");
        if (shareForm) {
            shareForm.addEventListener("submit", e => {
                clearFormErrors(shareForm);
                const email = document.getElementById("shareEmail");
                if (!emailRegex.test((email.value || "").trim())) {
                    setFieldError(email, "لطفاً ایمیل معتبر کاربر مقصد را وارد کنید.");
                    e.preventDefault();
                }
            });
        }

        // اعتبارسنجی فرم افزودن / ویرایش یادداشت شخصی
        const noteForm = document.getElementById("noteForm");
        if (noteForm) {
            noteForm.addEventListener("submit", e => {
                clearFormErrors(noteForm);
                const text = document.getElementById("notePrivateText");
                if ((text.value || "").trim().length < 2) {
                    setFieldError(text, "متن یادداشت شخصی باید حداقل ۲ کاراکتر باشد.");
                    e.preventDefault();
                }
            });
        }

        document.querySelectorAll(".js-note-edit-form").forEach(form => {
            form.addEventListener("submit", e => {
                clearFormErrors(form);
                const text = form.querySelector("textarea[name='PrivateText']");
                if ((text?.value || "").trim().length < 2) {
                    setFieldError(text, "متن یادداشت شخصی باید حداقل ۲ کاراکتر باشد.");
                    e.preventDefault();
                }
            });
        });

        // اعتبارسنجی فرم افزودن / ویرایش نظر
        const commentForm = document.getElementById("commentForm");
        if (commentForm) {
            commentForm.addEventListener("submit", e => {
                clearFormErrors(commentForm);
                let ok = true;
                const section = document.getElementById("commentSection");
                const text = document.getElementById("commentText");
                if ((section.value || "").trim().length > 150) {
                    setFieldError(section, "عنوان بخش نباید بیشتر از ۱۵۰ کاراکتر باشد.");
                    ok = false;
                }
                if ((text.value || "").trim().length < 2) {
                    setFieldError(text, "متن نظر باید حداقل ۲ کاراکتر باشد.");
                    ok = false;
                }
                if (!ok) e.preventDefault();
            });
        }

        document.querySelectorAll(".js-comment-edit-form").forEach(form => {
            form.addEventListener("submit", e => {
                clearFormErrors(form);
                let ok = true;
                const section = form.querySelector("input[name='TargetSection']");
                const text = form.querySelector("textarea[name='CommentText']");
                if ((section?.value || "").trim().length > 150) {
                    setFieldError(section, "عنوان بخش نباید بیشتر از ۱۵۰ کاراکتر باشد.");
                    ok = false;
                }
                if ((text?.value || "").trim().length < 2) {
                    setFieldError(text, "متن نظر باید حداقل ۲ کاراکتر باشد.");
                    ok = false;
                }
                if (!ok) e.preventDefault();
            });
        });

        // مدیریت افزودن / ویرایش دسته‌بندی در پنل ادمین
        const categoryForm = document.getElementById("categoryForm");
        if (categoryForm) {
            const titleHeading = document.getElementById("categoryFormTitle");
            const titleInput = document.getElementById("categoryTitle");
            const descInput = document.getElementById("categoryDescription");
            const cancelBtn = document.getElementById("btnCancelEditCategory");
            const createUrl = categoryForm.dataset.createUrl || "/Admin/CreateCategory";
            const editBaseUrl = categoryForm.dataset.editBaseUrl || "/Admin/UpdateCategory";

            document.querySelectorAll(".js-edit-category").forEach(btn => {
                btn.addEventListener("click", () => {
                    clearFormErrors(categoryForm);
                    categoryForm.action = `${editBaseUrl}/${btn.dataset.id}`;
                    titleHeading.textContent = "ویرایش دسته‌بندی";
                    titleInput.value = btn.dataset.title || "";
                    descInput.value = btn.dataset.description || "";
                    cancelBtn?.classList.remove("d-none");
                    titleInput.focus();
                });
            });

            cancelBtn?.addEventListener("click", () => {
                clearFormErrors(categoryForm);
                categoryForm.action = createUrl;
                categoryForm.reset();
                titleInput.value = "";
                descInput.value = "";
                titleHeading.textContent = "افزودن دسته‌بندی جدید";
                cancelBtn.classList.add("d-none");
            });

            categoryForm.addEventListener("submit", e => {
                clearFormErrors(categoryForm);
                let ok = true;
                if ((titleInput.value || "").trim().length < 2) {
                    setFieldError(titleInput, "عنوان دسته‌بندی باید حداقل ۲ کاراکتر باشد.");
                    ok = false;
                }
                if ((descInput.value || "").trim().length > 500) {
                    setFieldError(descInput, "توضیحات نباید بیشتر از ۵۰۰ کاراکتر باشد.");
                    ok = false;
                }
                if (!ok) e.preventDefault();
            });
        }
    });
})();