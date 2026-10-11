(() => {
    "use strict";

    const WARNING_TOOLTIP =
        "확인되지 않은 외부 링크입니다. 접속 전 주소를 반드시 확인해 주세요. " +
        "인증되지 않은 링크 접속으로 발생하는 피해에 대해서는 책임지지 않습니다.";

    const WARNING_TITLE = "확인되지 않은 링크";

    const WARNING_MESSAGE =
        "SafeGG에서 인증하거나 안전성을 확인한 주소가 아닙니다. " +
        "접속 전 링크 주소를 다시 확인해 주세요.\n\n" +
        "인증되지 않은 링크 접속으로 발생하는 피해에 대해서는 SafeGG가 책임지지 않습니다.\n\n" +
        "이 링크로 이동하시겠습니까?";

    // http(s), www, 일반 도메인, localhost, IPv4 형태의 링크 텍스트를 찾는다.
    const LINK_PATTERN = /(?:https?:\/\/|www\.)[^\s<]+|(?:localhost(?::\d+)?|(?:\d{1,3}\.){3}\d{1,3})(?:\/[^\s<]*)?|(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,63}(?::\d+)?(?:\/[^\s<]*)?/gi;

    let pendingUrl = null;
    let modalElements = null;

    function normalizeHost(hostname) {
        return (hostname || "")
            .toLowerCase()
            .replace(/^www\./, "");
    }

    function normalizeUrlText(text) {
        if (/^https?:\/\//i.test(text)) {
            return text;
        }

        if (/^www\./i.test(text)) {
            return "https://" + text;
        }

        if (/^(?:localhost|(?:\d{1,3}\.){3}\d{1,3})(?::\d+)?(?:\/|$)/i.test(text)) {
            return window.location.protocol + "//" + text;
        }

        return "https://" + text;
    }

    function tryParseUrl(text) {
        try {
            const url = new URL(normalizeUrlText(text), window.location.origin);

            if (url.protocol !== "http:" && url.protocol !== "https:") {
                return null;
            }

            return url;
        }
        catch {
            return null;
        }
    }

    function isSafeGGInternalLink(url) {
        return normalizeHost(url.hostname) === normalizeHost(window.location.hostname);
    }

    function splitTrailingPunctuation(rawText) {
        let linkText = rawText;
        let trailing = "";
        const trailingPattern = /[.,!?;:'"\)\]\}，。！？；：]$/;

        while (linkText && trailingPattern.test(linkText)) {
            trailing = linkText.slice(-1) + trailing;
            linkText = linkText.slice(0, -1);
        }

        return { linkText, trailing };
    }

    function createSafeLink(url, label) {
        const anchor = document.createElement("a");
        anchor.className = "comment-detected-link internal";
        anchor.href = url.href;
        anchor.textContent = label;
        anchor.rel = "noopener noreferrer";
        return anchor;
    }

    function openWarningModal(url) {
        pendingUrl = url;
        ensureWarningModal();

        modalElements.address.textContent = url;
        modalElements.backdrop.classList.add("show");
        modalElements.backdrop.setAttribute("aria-hidden", "false");
        modalElements.confirm.focus();
    }

    function closeWarningModal() {
        if (!modalElements) {
            return;
        }

        pendingUrl = null;
        modalElements.backdrop.classList.remove("show");
        modalElements.backdrop.setAttribute("aria-hidden", "true");
    }

    function createExternalLink(url, label) {
        const group = document.createElement("span");
        group.className = "comment-external-link-group";

        const anchor = document.createElement("a");
        anchor.className = "comment-detected-link external";
        anchor.href = url.href;
        anchor.textContent = label;
        anchor.rel = "noopener noreferrer";
        anchor.dataset.externalUrl = url.href;

        anchor.addEventListener("click", (event) => {
            event.preventDefault();
            openWarningModal(url.href);
        });

        const warningButton = document.createElement("button");
        warningButton.type = "button";
        warningButton.className = "comment-link-warning";
        warningButton.setAttribute("aria-label", WARNING_TOOLTIP);
        warningButton.setAttribute("data-tooltip", WARNING_TOOLTIP);
        warningButton.textContent = "⚠";

        // 경고 아이콘을 눌러도 해당 링크에 대한 동일한 확인 팝업을 띄운다.
        warningButton.addEventListener("click", (event) => {
            event.preventDefault();
            event.stopPropagation();
            openWarningModal(url.href);
        });

        group.append(anchor, warningButton);
        return group;
    }

    function linkifyComment(element) {
        // Razor가 HTML 인코딩한 순수 텍스트만 읽고, DOM 노드로 다시 조립한다.
        // 사용자 입력을 innerHTML로 넣지 않으므로 링크 변환 과정에서 XSS를 만들지 않는다.
        const originalText = element.textContent || "";
        const fragment = document.createDocumentFragment();
        let lastIndex = 0;
        let match;

        LINK_PATTERN.lastIndex = 0;

        while ((match = LINK_PATTERN.exec(originalText)) !== null) {
            const startIndex = match.index;
            const rawMatch = match[0];

            // 이메일 주소의 @ 뒤쪽 도메인은 링크로 오인하지 않는다.
            if (startIndex > 0 && originalText[startIndex - 1] === "@") {
                continue;
            }

            const { linkText, trailing } = splitTrailingPunctuation(rawMatch);
            const parsedUrl = tryParseUrl(linkText);

            if (!parsedUrl || !linkText) {
                continue;
            }

            fragment.append(document.createTextNode(originalText.slice(lastIndex, startIndex)));

            if (isSafeGGInternalLink(parsedUrl)) {
                fragment.append(createSafeLink(parsedUrl, linkText));
            }
            else {
                fragment.append(createExternalLink(parsedUrl, linkText));
            }

            if (trailing) {
                fragment.append(document.createTextNode(trailing));
            }

            lastIndex = startIndex + rawMatch.length;
        }

        if (lastIndex === 0) {
            return;
        }

        fragment.append(document.createTextNode(originalText.slice(lastIndex)));
        element.replaceChildren(fragment);
    }

    function ensureWarningModal() {
        if (modalElements) {
            return;
        }

        const backdrop = document.createElement("div");
        backdrop.className = "external-link-warning-backdrop";
        backdrop.setAttribute("aria-hidden", "true");

        const dialog = document.createElement("div");
        dialog.className = "external-link-warning-dialog";
        dialog.setAttribute("role", "dialog");
        dialog.setAttribute("aria-modal", "true");
        dialog.setAttribute("aria-labelledby", "external-link-warning-title");

        const icon = document.createElement("div");
        icon.className = "external-link-warning-dialog-icon";
        icon.textContent = "⚠";

        const title = document.createElement("h3");
        title.id = "external-link-warning-title";
        title.textContent = WARNING_TITLE;

        const message = document.createElement("p");
        message.className = "external-link-warning-message";
        message.textContent = WARNING_MESSAGE;

        const addressLabel = document.createElement("strong");
        addressLabel.className = "external-link-warning-address-label";
        addressLabel.textContent = "이동할 주소";

        const address = document.createElement("div");
        address.className = "external-link-warning-address";

        const actions = document.createElement("div");
        actions.className = "external-link-warning-actions";

        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.className = "external-link-warning-cancel";
        cancel.textContent = "취소";

        const confirm = document.createElement("button");
        confirm.type = "button";
        confirm.className = "external-link-warning-confirm";
        confirm.textContent = "확인";

        cancel.addEventListener("click", closeWarningModal);

        confirm.addEventListener("click", () => {
            if (!pendingUrl) {
                closeWarningModal();
                return;
            }

            const targetUrl = pendingUrl;
            closeWarningModal();

            // 확인을 누른 경우에만 실제 외부 주소로 이동한다.
            window.location.href = targetUrl;
        });

        backdrop.addEventListener("click", (event) => {
            if (event.target === backdrop) {
                closeWarningModal();
            }
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && backdrop.classList.contains("show")) {
                closeWarningModal();
            }
        });

        actions.append(cancel, confirm);
        dialog.append(icon, title, message, addressLabel, address, actions);
        backdrop.append(dialog);
        document.body.append(backdrop);

        modalElements = {
            backdrop,
            address,
            confirm,
            cancel
        };
    }

    function initialize() {
        document
            .querySelectorAll(".comment-content")
            .forEach(linkifyComment);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialize);
    }
    else {
        initialize();
    }
})();
