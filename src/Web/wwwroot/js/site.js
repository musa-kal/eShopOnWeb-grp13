// Inline script and javascript: links are blocked by the Content Security Policy,
// so page behaviour is wired up here.
document.addEventListener('click', function (event) {
    var submitLink = event.target.closest('[data-submit-form]');
    if (submitLink) {
        event.preventDefault();
        document.getElementById(submitLink.getAttribute('data-submit-form')).submit();
        return;
    }

    var dismissButton = event.target.closest('[data-dismiss="alert"]');
    if (dismissButton) {
        var alert = dismissButton.closest('.alert');
        if (alert) {
            alert.remove();
        }
    }
});
