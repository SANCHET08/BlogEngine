// Blog Engine JavaScript Bundle

document.addEventListener("DOMContentLoaded", function () {

    console.log("Blog Engine JavaScript Bundle Loaded");

    // Delete confirmation
    const deleteForms = document.querySelectorAll(".delete-form");

    deleteForms.forEach(function (form) {

        form.addEventListener("submit", function (event) {

            const confirmDelete = confirm(
                "Are you sure you want to delete this article?"
            );

            if (!confirmDelete) {
                event.preventDefault();
            }

        });

    });

});
// Bootstrap AngularJS only on the static preview. Article content stays outside its scope.
(() => {
    const picker = document.getElementById("theme-picker");
    if (!picker) return;
    const sample = picker.querySelector(".sample");
    if (window.angular) {
        sample.className = "sample";
        angular.module("blogDesign", []).run(["$rootScope", scope => {
            scope.layout = picker.dataset.current;
        }]);
        angular.bootstrap(picker, ["blogDesign"]);
    } else {
        picker.querySelector("select").addEventListener("change", event => {
            sample.className = "sample " + event.target.value;
        });
    }
})();
