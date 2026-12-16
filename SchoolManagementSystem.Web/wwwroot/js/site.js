(function () {
    "use strict";

    // Мобилно sidebar меню
    const sidebar = document.getElementById("appSidebar");
    const toggle = document.getElementById("sidebarToggle");
    const close = document.getElementById("sidebarClose");
    const backdrop = document.getElementById("sidebarBackdrop");

    function openSidebar() {
        if (!sidebar) return;
        sidebar.classList.add("show");
        if (backdrop) backdrop.classList.add("show");
        document.body.style.overflow = "hidden";
    }

    function closeSidebar() {
        if (!sidebar) return;
        sidebar.classList.remove("show");
        if (backdrop) backdrop.classList.remove("show");
        document.body.style.overflow = "";
    }

    if (toggle) toggle.addEventListener("click", openSidebar);
    if (close) close.addEventListener("click", closeSidebar);
    if (backdrop) backdrop.addEventListener("click", closeSidebar);

    // Активен елемент в навигацията според текущия URL
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll(".sidebar-nav .nav-item").forEach(function (link) {
        const href = (link.getAttribute("href") || "").toLowerCase();
        if (!href) return;
        if (path === href || (href !== "/" && path.startsWith(href + "/"))) {
            link.classList.add("active");
        }
    });

    // Потвърждение при изтриване / архивиране
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            const message = form.getAttribute("data-confirm") || "Сигурни ли сте?";
            if (!window.confirm(message)) {
                event.preventDefault();
            }
        });
    });

    // Филтър на таблици в реално време (data-table-filter="#tableId")
    document.querySelectorAll("[data-table-filter]").forEach(function (input) {
        const table = document.querySelector(input.getAttribute("data-table-filter"));
        if (!table) return;
        input.addEventListener("input", function () {
            const term = input.value.trim().toLowerCase();
            table.querySelectorAll("tbody tr").forEach(function (row) {
                if (row.hasAttribute("data-filter-skip")) return;
                row.style.display = row.textContent.toLowerCase().includes(term) ? "" : "none";
            });
        });
    });

    // Зависими select полета: subject select филтрира по избран клас (data-class-id)
    document.querySelectorAll("select[data-filter-by-class]").forEach(function (subjectSelect) {
        const classSelect = document.querySelector(subjectSelect.getAttribute("data-filter-by-class"));
        if (!classSelect) return;

        function filterOptions(keepSelection) {
            const classId = classSelect.value;
            let firstVisible = null;
            Array.from(subjectSelect.options).forEach(function (option) {
                if (!option.value) return;
                const matches = !option.dataset.classId || option.dataset.classId === classId ||
                    option.dataset.classId.split(",").includes(classId);
                option.hidden = !matches;
                option.disabled = !matches;
                if (matches && !firstVisible) firstVisible = option;
            });
            const selected = subjectSelect.selectedOptions[0];
            if (keepSelection && selected && !selected.disabled && selected.value) return;
            if (firstVisible) subjectSelect.value = firstVisible.value;
        }

        classSelect.addEventListener("change", function () { filterOptions(false); });
        filterOptions(true);
    });

    // Зависим избор на ученик според клас (опции с data-class-id)
    document.querySelectorAll("select[data-filter-students-by-class]").forEach(function (studentSelect) {
        const classSelect = document.querySelector(studentSelect.getAttribute("data-filter-students-by-class"));
        if (!classSelect) return;

        function filterStudents() {
            const classId = classSelect.value;
            let firstVisible = null;
            Array.from(studentSelect.options).forEach(function (option) {
                if (!option.value) return;
                const matches = !classId || option.dataset.classId === classId;
                option.hidden = !matches;
                option.disabled = !matches;
                if (matches && !firstVisible) firstVisible = option;
            });
            const selected = studentSelect.selectedOptions[0];
            if (selected && !selected.disabled && selected.value) return;
            if (firstVisible) studentSelect.value = firstVisible.value;
        }

        classSelect.addEventListener("change", filterStudents);
        filterStudents();
    });
})();
