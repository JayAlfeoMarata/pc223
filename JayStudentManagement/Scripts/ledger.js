$(document).ready(function () {

    // Reuse the endpoint from Payments controller!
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

    function showAlert(msg) {
        $('#uiAlert').text(msg).removeClass('is-hidden');
    }

    // Trigger Ledger Load
    $('#ddlStudent').change(function () {
        var studentId = $(this).val();
        var studentName = $("#ddlStudent option:selected").text();

        $('#ledgerPanel').addClass('is-hidden');
        $('#uiAlert').addClass('is-hidden');
        $('#btnPrint').prop('disabled', true);

        if (!studentId) return;

        $.ajax({
            url: '/Reports/GetLedgerData',
            type: 'GET',
            data: { studentId: studentId },
            success: function (res) {
                if (!res.success) {
                    showAlert(res.message);
                    return;
                }

                // 1. Fill Headers
                $('#lblStudentId').text(studentId);
                $('#lblStudentName').text(studentName);
                $('#lblSy').text(res.summary.sy);
                $('#lblDate').text(res.summary.dateAssessed);

                // 2. Fill Assessment
                $('#lblGross').text(res.summary.gross.toFixed(2));
                $('#lblSchDed').text(res.summary.schDed.toFixed(2));
                $('#lblDiscDed').text(res.summary.discDed.toFixed(2));
                $('#lblNet').text(res.summary.net.toFixed(2));

                // 3. Fill Payment Table
                var rows = '';
                if (res.payments.length === 0) {
                    rows = '<tr><td colspan="5" class="has-text-centered has-text-grey is-italic">No payments recorded yet.</td></tr>';
                } else {
                    $.each(res.payments, function (i, p) {
                        rows += `<tr>
                                    <td>${p.Date}</td>
                                    <td><strong>#${p.ReceiptNo}</strong></td>
                                    <td>${p.Term}</td>
                                    <td>${p.Cashier}</td>
                                    <td class="has-text-right">${p.Amount.toFixed(2)}</td>
                                 </tr>`;
                    });
                }
                $('#paymentTableBody').html(rows);

                // 4. Fill Final Balances
                $('#lblTotalPaid').text(res.summary.totalPaid.toFixed(2));
                $('#lblBalance').text(res.summary.balance.toFixed(2));

                // Show UI
                $('#ledgerPanel').removeClass('is-hidden');
                $('#btnPrint').prop('disabled', false);
            }
        });
    });

});