$(document).ready(function () {

    // Intercept form submission
    $('#frmLogin').submit(function (e) {
        e.preventDefault(); // Prevent page reload

        // Get values
        var username = $('#txtUsername').val();
        var password = $('#txtPassword').val();
        var $btn = $('#btnLogin');
        var $alert = $('#loginAlert');

        // UI Loading state
        $btn.addClass('is-loading');
        $btn.prop('disabled', true);
        $alert.addClass('is-hidden'); // hide any previous error

        // Execute AJAX POST
        $.ajax({
            url: '/Auth/Authenticate',
            type: 'POST',
            data: {
                username: username,
                password: password
            },
            success: function (response) {
                if (response.success) {
                    // Redirect based on role
                    window.location.href = response.redirect;
                } else {
                    // Show error in the DOM
                    $alert.text(response.message);
                    $alert.removeClass('is-hidden');
                    // Reset button
                    $btn.removeClass('is-loading');
                    $btn.prop('disabled', false);
                }
            },
            error: function () {
                $alert.text("Server error occurred. Please try again.");
                $alert.removeClass('is-hidden');
                $btn.removeClass('is-loading');
                $btn.prop('disabled', false);
            }
        });
    });

});