// EDA website scripts
(function () {
    "use strict";
    document.documentElement.classList.add("js");

    // ---------- Texts in the page's language ----------
    // The layout writes the "Shared.Js" translations into #eda-texts (Resources/Translations/{language}/Shared.json)
    var texts = {};
    try { texts = JSON.parse(document.getElementById("eda-texts").textContent) || {}; } catch (err) { texts = {}; }
    var t = function (key) { return texts[key] || ""; };
    var isRtl = document.documentElement.dir === "rtl";

    // ---------- Language switcher: remember the choice for the next visit ----------
    // The server reads this cookie only when someone opens the home page directly (Localization/LanguageRouting.cs)
    document.querySelectorAll("[data-eda-lang]").forEach(function (link) {
        link.addEventListener("click", function () {
            document.cookie = "eda_lang=" + encodeURIComponent(link.dataset.edaLang) + "; path=/; max-age=31536000; samesite=lax";
        });
    });

    // ---------- Reveal-on-scroll for cards and section content ----------
    var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var revealTargets = document.querySelectorAll(
        ".eda-service-card, .eda-project-card, .eda-value, .eda-client, .eda-process li, .eda-sectors div, .eda-section-head, .eda-contact-card, .eda-tl-copy, .eda-tl-visual");
    if ("IntersectionObserver" in window) {
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    observer.unobserve(entry.target);
                }
            });
        }, { rootMargin: "0px 0px -40px 0px" });
        revealTargets.forEach(function (el) {
            el.classList.add("eda-reveal");
            observer.observe(el);
        });
    }

    // ---------- Count-up numbers (TRANE license card) ----------
    var counters = document.querySelectorAll("[data-eda-count]");
    if (counters.length && "IntersectionObserver" in window && !reduceMotion) {
        var countObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                countObserver.unobserve(entry.target);
                var el = entry.target;
                var end = parseInt(el.dataset.edaCount, 10) || 0;
                var start = null;
                var step = function (ts) {
                    if (start === null) start = ts;
                    var p = Math.min((ts - start) / 1400, 1);
                    el.textContent = Math.round(end * (1 - Math.pow(1 - p, 3))); // ease-out
                    if (p < 1) requestAnimationFrame(step);
                };
                requestAnimationFrame(step);
            });
        }, { threshold: 0.6 });
        counters.forEach(function (el) {
            el.textContent = "0";
            countObserver.observe(el);
        });
    }

    // ---------- TRANE license card: gentle 3D tilt that follows the pointer ----------
    var tiltCard = document.querySelector("[data-eda-tilt]");
    if (tiltCard && !reduceMotion && window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
        tiltCard.addEventListener("pointermove", function (e) {
            var r = tiltCard.getBoundingClientRect();
            var x = (e.clientX - r.left) / r.width;
            var y = (e.clientY - r.top) / r.height;
            tiltCard.classList.add("is-tilting");
            tiltCard.style.setProperty("--ry", ((x - 0.5) * 10).toFixed(2) + "deg");
            tiltCard.style.setProperty("--rx", ((0.5 - y) * 8).toFixed(2) + "deg");
            tiltCard.style.setProperty("--mx", (x * 100).toFixed(1) + "%");
            tiltCard.style.setProperty("--my", (y * 100).toFixed(1) + "%");
        });
        tiltCard.addEventListener("pointerleave", function () {
            tiltCard.classList.remove("is-tilting");
            tiltCard.style.setProperty("--rx", "0deg");
            tiltCard.style.setProperty("--ry", "0deg");
        });
    }

    // ---------- Lightbox (project galleries, certificates) ----------
    var modalEl = document.getElementById("edaLightbox");
    if (modalEl && window.bootstrap) {
        var modal = new bootstrap.Modal(modalEl);
        var img = modalEl.querySelector(".eda-lightbox-img");
        var caption = modalEl.querySelector(".eda-lightbox-caption");
        var group = [];
        var current = 0;

        var show = function (i) {
            current = (i + group.length) % group.length;
            var link = group[current];
            img.src = link.getAttribute("href");
            img.alt = link.querySelector("img") ? link.querySelector("img").alt : "";
            var text = link.dataset.caption || "";
            caption.textContent = group.length > 1 ? text + " (" + (current + 1) + " / " + group.length + ")" : text;
        };

        document.addEventListener("click", function (e) {
            var link = e.target.closest("[data-eda-lightbox]");
            if (!link) return;
            e.preventDefault();
            var name = link.dataset.edaLightbox;
            group = name
                ? Array.prototype.slice.call(document.querySelectorAll('[data-eda-lightbox="' + name + '"]'))
                : [link];
            modalEl.classList.toggle("is-single", group.length < 2);
            show(group.indexOf(link));
            modal.show();
        });

        // "Previous" sits at the start of the reading direction: on the right in Arabic, on the left in English
        modalEl.querySelector(".eda-lightbox-prev").addEventListener("click", function () { show(current - 1); });
        modalEl.querySelector(".eda-lightbox-next").addEventListener("click", function () { show(current + 1); });
        modalEl.addEventListener("keydown", function (e) {
            if (e.key === "ArrowRight") show(isRtl ? current - 1 : current + 1);
            if (e.key === "ArrowLeft") show(isRtl ? current + 1 : current - 1);
        });
    }

    // ---------- Project gallery: "show all photos" ----------
    document.querySelectorAll("[data-eda-gallery-toggle]").forEach(function (button) {
        button.addEventListener("click", function () {
            var gallery = document.getElementById(button.dataset.edaGalleryToggle);
            if (gallery) gallery.classList.add("is-expanded");
            button.remove();
        });
    });

    // ---------- Contact form: send the same details over WhatsApp ----------
    var waButton = document.getElementById("sendWhatsApp");
    if (waButton) {
        waButton.addEventListener("click", function () {
            var form = document.getElementById("contactForm");
            var val = function (name) {
                var field = form.querySelector('[name="' + name + '"]');
                return field ? field.value.trim() : "";
            };
            // The lists send slugs; the message shows the names as the visitor saw them
            var chosen = function (name) {
                var list = form.querySelector('[name="' + name + '"]');
                return list && list.value ? list.options[list.selectedIndex].text.trim() : "";
            };
            var files = form.querySelector('[name="Attachments"]');
            var lines = [t("whatsAppIntro")];
            if (val("Name")) lines.push(t("whatsAppName") + " " + val("Name"));
            if (val("Phone")) lines.push(t("whatsAppPhone") + " " + val("Phone"));
            if (val("City")) lines.push(t("whatsAppCity") + " " + val("City"));
            if (chosen("Service")) lines.push(t("whatsAppService") + " " + chosen("Service"));
            if (chosen("FacilityType")) lines.push(t("whatsAppFacility") + " " + chosen("FacilityType"));
            if (val("Message")) lines.push(t("whatsAppDetails") + " " + val("Message"));
            // A WhatsApp link cannot carry files: the visitor sends them in the chat
            if (files && files.files && files.files.length) lines.push(t("whatsAppAttachments"));
            window.open("https://wa.me/" + waButton.dataset.wa + "?text=" + encodeURIComponent(lines.join("\n")), "_blank", "noopener");
        });
    }

    // ---------- Contact form: check the attached files as soon as they are chosen ----------
    // Same limits as the server (Services/ContactAttachments.cs), written into the input's data-eda-files-* attributes
    var fileInput = document.querySelector("[data-eda-files]");
    if (fileInput) {
        var fileMessage = document.querySelector('[data-valmsg-for="' + fileInput.name + '"]');
        var fileBox = fileInput.closest(".eda-file");
        var fileNames = fileBox && fileBox.querySelector("[data-eda-file-names]");
        // The picker's own text is in the page's language: the chosen files' names, or "no file chosen"
        var showFileNames = function () {
            var names = Array.prototype.map.call(fileInput.files || [], function (f) { return f.name; });
            if (fileNames) {
                fileNames.textContent = names.length ? "" : fileNames.dataset.empty;
                // Each name in its own <bdi>, so Arabic and English names keep their own direction side by side
                names.forEach(function (name, i) {
                    if (i) fileNames.appendChild(document.createTextNode(isRtl ? "، " : ", "));
                    fileNames.appendChild(document.createElement("bdi")).textContent = name;
                });
            }
            if (fileBox) fileBox.classList.toggle("has-files", names.length > 0);
        };
        showFileNames(); // the browser may restore a choice when coming back to the page
        fileInput.addEventListener("change", function () {
            var files = Array.prototype.slice.call(fileInput.files || []);
            var allowed = fileInput.accept.toLowerCase().split(",");
            var total = files.reduce(function (sum, f) { return sum + f.size; }, 0);
            var wrongType = files.filter(function (f) {
                var dot = f.name.lastIndexOf(".");
                return dot < 0 || allowed.indexOf(f.name.slice(dot).toLowerCase()) < 0;
            })[0];
            var problem = "";
            if (wrongType) problem = fileInput.dataset.edaFilesMsgType.replace("{0}", wrongType.name);
            else if (files.length > Number(fileInput.dataset.edaFilesMax)) problem = fileInput.dataset.edaFilesMsgCount;
            else if (total > Number(fileInput.dataset.edaFilesMaxBytes)) problem = fileInput.dataset.edaFilesMsgSize;
            if (problem) fileInput.value = ""; // nothing unsuitable is sent; the visitor chooses again
            fileInput.classList.toggle("input-validation-error", !!problem);
            if (fileMessage) fileMessage.textContent = problem;
            showFileNames();
        });
    }

    // ---------- Static preview (GitHub Pages): no server to post the form to ----------
    // #previewNotice is only rendered when the site runs with StaticPreview=true
    var previewNotice = document.getElementById("previewNotice");
    var previewForm = document.getElementById("contactForm");
    if (previewNotice && previewForm) {
        previewForm.addEventListener("submit", function (e) {
            e.preventDefault();
            var $ = window.jQuery;
            if ($ && $.fn.valid && !$(previewForm).valid()) return;
            previewNotice.classList.remove("d-none");
            previewNotice.classList.add("d-flex");
            previewNotice.scrollIntoView({ behavior: "smooth", block: "center" });
        });
    }

    // ---------- Contact form: block double submits while the email is being sent ----------
    var contactForm = document.getElementById("contactForm");
    var submitButton = contactForm && contactForm.querySelector('button[type="submit"]');
    if (submitButton && !previewNotice) {
        var submitLabel = submitButton.innerHTML;
        contactForm.addEventListener("submit", function () {
            var $ = window.jQuery;
            if ($ && $.fn.valid && !$(contactForm).valid()) return;
            submitButton.disabled = true;
            submitButton.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> ';
            submitButton.appendChild(document.createTextNode(t("sending")));
        });
        // Coming back with the browser's back button can restore the page with the button still disabled
        window.addEventListener("pageshow", function () {
            submitButton.disabled = false;
            submitButton.innerHTML = submitLabel;
        });
    }

    // ---------- Analytics: count calls, WhatsApp chats and sent forms as leads ----------
    // gtag only exists when a GA4 measurement ID is set in appsettings ("Analytics"); otherwise nothing runs.
    // Mark click_call, click_whatsapp and generate_lead as key events in GA4 to see leads per page and source.
    if (typeof window.gtag === "function") {
        document.addEventListener("click", function (e) {
            var link = e.target.closest("a[href]");
            if (!link) return;
            var href = link.getAttribute("href");
            if (href.indexOf("tel:") === 0) {
                window.gtag("event", "click_call", { link_url: href });
            } else if (href.indexOf("https://wa.me/") === 0) {
                window.gtag("event", "click_whatsapp", { link_url: href.split("?")[0] }); // the message text stays private
            } else if (href.indexOf("mailto:") === 0) {
                window.gtag("event", "click_email");
            }
        });
        var waFormButton = document.getElementById("sendWhatsApp");
        if (waFormButton) {
            waFormButton.addEventListener("click", function () {
                window.gtag("event", "click_whatsapp", { form: "contact" });
            });
        }
        // The thank-you message is only shown after a contact request was received
        if (document.querySelector("[data-eda-lead]")) {
            window.gtag("event", "generate_lead", { form: "contact" });
        }
    }
})();
