(function () {
    const courseId = window.courseChat.courseId;
    const currentUserId = window.courseChat.currentUserId;
    const log = document.getElementById("chatMessages");
    const form = document.getElementById("chatForm");
    const input = document.getElementById("chatInput");
    const errorBox = document.getElementById("chatError");

    function showError(message) {
        errorBox.textContent = message;
        errorBox.classList.remove("d-none");
    }

    function clearError() {
        errorBox.textContent = "";
        errorBox.classList.add("d-none");
    }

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
        return date.toLocaleString([], { month: "short", day: "2-digit", hour: "2-digit", minute: "2-digit" });
    }

    function initials(name) {
        const parts = String(name || "").split(/[\s@._-]+/).filter(Boolean);
        if (!parts.length) return "?";
        if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
        return (parts[0][0] + parts[1][0]).toUpperCase();
    }

    function roleClass(role) {
        const value = String(role || "").toLowerCase();
        if (value === "mentor" || value === "admin") return value;
        return "student";
    }

    function appendMessage(message) {
        const empty = document.getElementById("chatEmpty");
        if (empty) empty.remove();

        const mine = message.senderUserId === currentUserId;
        const item = document.createElement("div");
        item.className = "chat-row " + roleClass(message.senderRole) + (mine ? " mine" : "");
        item.innerHTML =
            '<div class="chat-avatar">' + escapeHtml(initials(message.senderName)) + "</div>" +
            '<div class="chat-bubble">' +
            '<div class="chat-meta">' +
            "<strong>" + escapeHtml(mine ? "You" : message.senderName) + "</strong>" +
            '<span class="role-pill">' + escapeHtml(message.senderRole) + "</span>" +
            '<small class="text-secondary">' + escapeHtml(formatTime(message.sentAt)) + "</small>" +
            "</div>" +
            "<p>" + escapeHtml(message.body) + "</p>" +
            "</div>";
        log.appendChild(item);
        log.scrollTop = log.scrollHeight;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/course")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveMessage", function (message) {
        if (message.courseId !== courseId) return;
        appendMessage(message);
    });

    connection.onreconnected(function () {
        connection.invoke("JoinCourse", courseId)
            .catch(function (err) { showError(err.message || "Could not rejoin chat."); });
    });

    connection.start()
        .then(function () { return connection.invoke("JoinCourse", courseId); })
        .catch(function (err) { showError(err.message || "Could not connect to chat."); });

    form.addEventListener("submit", function (event) {
        event.preventDefault();
        clearError();
        const body = input.value.trim();
        if (!body) return;

        connection.invoke("SendMessage", courseId, body)
            .then(function () { input.value = ""; })
            .catch(function (err) { showError(err.message || "Could not send the message."); });
    });

    log.scrollTop = log.scrollHeight;
})();
