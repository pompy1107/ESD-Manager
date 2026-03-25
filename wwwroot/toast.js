window.showToast = function () {
    const t = document.getElementById("toast");
    t.style.display = "block";

    setTimeout(() => { t.style.opacity = "1"; }, 20); // fade-in

    setTimeout(() => {
        t.style.opacity = "0"; // fade-out
        setTimeout(() => t.style.display = "none", 300);
    }, 2500);
};