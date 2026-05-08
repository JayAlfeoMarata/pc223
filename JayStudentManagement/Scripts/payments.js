$(document).ready(function () {

    loadAssessedStudents();

    function loadAssessedStudents() {
        $.ajax({
            url: '/Payments/GetAssessedStudents',
            type: 'GET',
            success: function (data) {
                var opts = '<option value="">-- Select Assessed Student --</option>';
                $.each(data, function (i, s) { opts += `<option value="${s.ID}">${s.Name}</option>`; });
                $('#ddlStudent').html(opts);
            }
        });
    }

    function showAlert(msg, isSuccess = false) {
        $('#uiAlert, #uiSuccess').addClass('is-hidden');
        if (isSuccess) {
            $('#uiSuccess').text(msg).removeClass('is-hidden');
        } else {
            $('#uiAlert').text(msg).removeClass('is-hidden');
        }
    }

    // Load Balance when student selected
    $('#ddlStudent').change(function () {
        var studentId = $(this).val();
        $('#paymentPanel').addClass('is-hidden');
        $('#uiAlert, #uiSuccess').addClass('is-hidden');
        $('#txtAmount').val('');

        if (!studentId) return;

        refreshBalance(studentId);
    });

    function refreshBalance(studentId) {
        $.ajax({
            url: '/Payments/GetStudentBalance',
            type: 'GET',
            data: { studentId: studentId },
            success: function (res) {
                if (!res.success) {
                    showAlert(res.message);
                    return;
                }

                // Update UI Labels
                $('#lblAssessed').text(res.assessed.toFixed(2));
                $('#lblPaid').text(res.paid.toFixed(2));
                $('#lblBalance').text(res.balance.toFixed(2));

                // Lock form if fully paid
                if (res.balance <= 0) {
                    $('#txtAmount').prop('disabled', true);
                    $('#btnSavePayment').prop('disabled', true);
                    $('#txtAmount').attr('placeholder', 'Fully Paid');
                } else {
                    $('#txtAmount').prop('disabled', false);
                    $('#btnSavePayment').prop('disabled', false);
                    $('#txtAmount').attr('placeholder', '0.00');
                }

                $('#paymentPanel').removeClass('is-hidden');
            }
        });
    }

    // Save Payment
    $('#btnSavePayment').click(function () {
        var studentId = $('#ddlStudent').val();
        var term = $('#ddlTerm').val();
        var amount = parseFloat($('#txtAmount').val());
        var $btn = $(this);

        if (isNaN(amount) || amount <= 0) {
            showAlert("Please enter a valid amount greater than 0.");
            return;
        }

        // Frontend check (Backend will double check)
        var maxAllowed = parseFloat($('#lblBalance').text());
        if (amount > maxAllowed) {
            showAlert("Amount exceeds the outstanding balance of " + maxAllowed.toFixed(2));
            return;
        }

        $btn.addClass('is-loading').prop('disabled', true);

        $.ajax({
            url: '/Payments/SavePayment',
            type: 'POST',
            data: {
                studentId: studentId,
                term: term,
                amount: amount
            },
            success: function (res) {
                $btn.removeClass('is-loading').prop('disabled', false);
                if (res.success) {
                    $('#txtAmount').val(''); // clear input
                    showAlert(res.message, true); // show green success
                    refreshBalance(studentId); // dynamically reload balance!
                } else {
                    showAlert(res.message);
                }
            }
        });
    });

});