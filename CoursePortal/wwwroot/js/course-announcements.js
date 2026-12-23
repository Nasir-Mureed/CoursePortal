(function () {
    const courseId = window.courseAnnouncements.courseId;
    const list = document.getElementById("announcementList");

    function escapeHtml(value) {
        return String(value)
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;");
    }

    function formatTime(value) {
        const date = new Date(value);
        if (Number.isNaN(date.getTime())) return "";
        return date.toLocaleString([], {
            month: "short",
            day: "2-digit",
            year: "numeric",
            hour: "2-digit",
            minute: "2-digit"
        });
    }

    function prependAnnouncement(item) {
        const empty = document.getElementById("announcementEmpty");
        if (empty) empty.remove();

        const card = document.createElement("article");
        card.className = "notice-card";
        card.innerHTML =
            '<div class="d-flex justify-content-between gap-2 flex-wrap">' +
            '<h2 class="fw-bold mb-1">' + escapeHtml(item.title) + "</h2>" +
            '<small class="text-secondary">' + escapeHtml(formatTime(item.postedAt)) + "</small>" +
            "</div>" +
            '<p class="mb-0 text-secondary">' + escapeHtml(item.body) + "</p>";
        list.prepend(card);
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/course")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveAnnouncement", function (item) {
        if (item.courseId !== courseId) return;
        prependAnnouncement(item);
    });

    connection.onreconnected(function () {
        connection.invoke("JoinCourse", courseId).catch(function () { });
    });

    connection.start()
        .then(function () { return connection.invoke("JoinCourse", courseId); })
        .catch(function () { /* page still works from server-rendered list */ });
})();
