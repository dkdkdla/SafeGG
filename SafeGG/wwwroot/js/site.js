// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// ===== 좁은 화면: 왼쪽 사이드바 / 오른쪽 정보 패널 토글 =====
document.addEventListener("DOMContentLoaded", function () {
    var sidebarBtn = document.querySelector(".sidebar-toggle");
    var panelBtn = document.querySelector(".panel-toggle");
    var sidebar = document.querySelector(".sidebar");
    var rightPanel = document.getElementById("safeggRightPanel");
    var overlay = document.querySelector(".sidebar-overlay");

    if (!overlay) {
        return;
    }

    function closeAll() {
        if (sidebar) {
            sidebar.classList.remove("is-open");
        }
        if (rightPanel) {
            rightPanel.classList.remove("is-open");
        }
        overlay.classList.remove("is-open");
        if (sidebarBtn) {
            sidebarBtn.setAttribute("aria-expanded", "false");
        }
        if (panelBtn) {
            panelBtn.setAttribute("aria-expanded", "false");
        }
    }

    function openSidebar() {
        closeAll();
        if (!sidebar) {
            return;
        }
        sidebar.classList.add("is-open");
        overlay.classList.add("is-open");
        if (sidebarBtn) {
            sidebarBtn.setAttribute("aria-expanded", "true");
        }
    }

    function openRightPanel() {
        closeAll();
        if (!rightPanel) {
            return;
        }
        rightPanel.classList.add("is-open");
        overlay.classList.add("is-open");
        if (panelBtn) {
            panelBtn.setAttribute("aria-expanded", "true");
        }
    }

    if (sidebarBtn && sidebar) {
        sidebarBtn.addEventListener("click", function () {
            if (sidebar.classList.contains("is-open")) {
                closeAll();
            } else {
                openSidebar();
            }
        });
    }

    if (panelBtn && rightPanel) {
        panelBtn.addEventListener("click", function () {
            if (rightPanel.classList.contains("is-open")) {
                closeAll();
            } else {
                openRightPanel();
            }
        });
    }

    overlay.addEventListener("click", closeAll);
});

// ===== 상품 이미지 선택 미리보기 =====
document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("[data-image-input]").forEach(function (input) {
        var container = input.closest(".item-image-upload");
        var preview = container && container.querySelector("[data-image-preview]");
        var placeholder = container && container.querySelector("[data-image-placeholder]");
        var initialSource = preview ? preview.getAttribute("src") : null;

        input.addEventListener("change", function () {
            var file = input.files && input.files[0];

            if (!preview) return;

            if (!file) {
                if (initialSource) {
                    preview.src = initialSource;
                    preview.hidden = false;
                    preview.style.display = "block";
                    if (placeholder) placeholder.style.display = "none";
                } else {
                    preview.removeAttribute("src");
                    preview.hidden = true;
                    preview.style.display = "none";
                    if (placeholder) placeholder.style.display = "grid";
                }
                return;
            }

            var reader = new FileReader();
            reader.addEventListener("load", function (event) {
                preview.src = event.target.result;
                preview.hidden = false;
                preview.style.display = "block";
                if (placeholder) {
                    placeholder.hidden = true;
                    placeholder.style.display = "none";
                }
            });
            reader.readAsDataURL(file);
        });
    });
});

// ===== 경매 남은 시간 타이머 =====
document.addEventListener("DOMContentLoaded", function () {
    var timers = document.querySelectorAll("[data-auction-timer]");
    if (!timers.length) return;

    var reloaded = false;

    function formatDuration(milliseconds) {
        var totalSeconds = Math.max(0, Math.floor(milliseconds / 1000));
        var days = Math.floor(totalSeconds / 86400);
        var hours = Math.floor((totalSeconds % 86400) / 3600);
        var minutes = Math.floor((totalSeconds % 3600) / 60);
        var seconds = totalSeconds % 60;
        var time = [hours, minutes, seconds]
            .map(function (value) { return String(value).padStart(2, "0"); })
            .join(":");

        return days > 0 ? days + "일 " + time : time;
    }

    function updateTimers() {
        var now = Date.now();

        timers.forEach(function (timer) {
            var start = Date.parse(timer.dataset.auctionStart || "");
            var end = Date.parse(timer.dataset.auctionEnd || "");
            var label = timer.querySelector("[data-timer-label]");
            var value = timer.querySelector("[data-timer-value]");

            if (!value || Number.isNaN(end)) return;

            if (!Number.isNaN(start) && now < start) {
                if (label) label.textContent = "시작까지";
                value.textContent = formatDuration(start - now);
                timer.classList.remove("is-urgent", "is-ended");
                return;
            }

            if (now >= end) {
                if (label) label.textContent = "경매 상태";
                value.textContent = "종료됨";
                timer.classList.remove("is-urgent");
                timer.classList.add("is-ended");

                if (!reloaded && timer.dataset.reloadOnExpire === "true") {
                    reloaded = true;
                    window.setTimeout(function () { window.location.reload(); }, 1200);
                }
                return;
            }

            if (label) label.textContent = "남은 시간";
            value.textContent = formatDuration(end - now);
            timer.classList.toggle(
                "is-urgent",
                end - now <= 10 * 60 * 1000
            );
            timer.classList.remove("is-ended");
        });
    }

    updateTimers();
    window.setInterval(updateTimers, 1000);
});
// ===== 상품/경매 목록: 그리드/리스트 보기 전환 =====
function safeggInitViewToggle(containerSelector, gridBtnSelector, listBtnSelector, storageKey) {
    var container = document.querySelector(containerSelector);
    var gridBtn = document.querySelector(gridBtnSelector);
    var listBtn = document.querySelector(listBtnSelector);

    if (!container || !gridBtn || !listBtn) {
        return;
    }

    function applyMode(mode) {
        if (mode === "list") {
            container.classList.add("view-list");
            listBtn.classList.add("active");
            gridBtn.classList.remove("active");
        } else {
            container.classList.remove("view-list");
            gridBtn.classList.add("active");
            listBtn.classList.remove("active");
        }

        try {
            localStorage.setItem(storageKey, mode);
        } catch (e) {
            // 저장 실패해도 화면 전환 자체는 계속 동작
        }
    }

    var saved = null;
    try {
        saved = localStorage.getItem(storageKey);
    } catch (e) {
        saved = null;
    }

    applyMode(saved === "list" ? "list" : "grid");

    gridBtn.addEventListener("click", function () {
        applyMode("grid");
    });

    listBtn.addEventListener("click", function () {
        applyMode("list");
    });
}

// ===== 상품/경매 목록: 페이지네이션 (한 페이지당 개수 고정) =====
function safeggInitPaging(containerSelector, itemSelector, pagerSelector, pageSize) {
    var container = document.querySelector(containerSelector);
    var pager = document.querySelector(pagerSelector);

    if (!container || !pager) {
        return;
    }

    var items = Array.prototype.slice.call(container.querySelectorAll(itemSelector));
    var totalPages = Math.max(1, Math.ceil(items.length / pageSize));
    var currentPage = 1;

    function render() {
        items.forEach(function (el, idx) {
            var page = Math.floor(idx / pageSize) + 1;
            el.style.display = (page === currentPage) ? "" : "none";
        });

        pager.innerHTML = "";

        if (totalPages <= 1) {
            return;
        }

        var prev = document.createElement("button");
        prev.type = "button";
        prev.innerHTML = "&lt;";
        prev.disabled = currentPage === 1;
        prev.addEventListener("click", function () {
            if (currentPage > 1) {
                currentPage--;
                render();
            }
        });
        pager.appendChild(prev);

        for (var p = 1; p <= totalPages; p++) {
            (function (pageNum) {
                var btn = document.createElement("button");
                btn.type = "button";
                btn.textContent = pageNum;
                if (pageNum === currentPage) {
                    btn.classList.add("active");
                }
                btn.addEventListener("click", function () {
                    currentPage = pageNum;
                    render();
                });
                pager.appendChild(btn);
            })(p);
        }

        var next = document.createElement("button");
        next.type = "button";
        next.innerHTML = "&gt;";
        next.disabled = currentPage === totalPages;
        next.addEventListener("click", function () {
            if (currentPage < totalPages) {
                currentPage++;
                render();
            }
        });
        pager.appendChild(next);
    }

    render();
}
