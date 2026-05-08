$(document).ready(function () {

    // Automatically load the ledger for the logged-in student
    loadMyLedger();

    function loadMyLedger() {
        $.ajax({
            url: '/Student/GetMyLedgerData',
            type: 'GET',
            success: function (res) {
                $('#loader').addClass('is-hidden'); // Hide loading text

                if (!res.success) {
                    $('#uiAlert').text(res.message).removeClass('is-hidden');
                    return;
                }

                // 1. Fill Headers
                $('#lblStudentId').text(res.summary.studentId);
                $('#lblStudentName').text(res.summary.studentName);
                $('#lblSy').text(res.summary.sy);
                $('#lblDate').text(res.summary.dateAssessed);

                // 2. Fill Assessment Breakdown
                $('#lblGross').text(res.summary.gross.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                $('#lblSchDed').text(res.summary.schDed.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                $('#lblDiscDed').text(res.summary.discDed.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                $('#lblNet').text(res.summary.net.toLocaleString('en-US', { minimumFractionDigits: 2 }));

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
                                    <td class="has-text-right has-text-success has-text-weight-bold">
                                        $${p.Amount.toLocaleString('en-US', { minimumFractionDigits: 2 })}
                                    </td>
                                 </tr>`;
                    });
                }
                $('#paymentTableBody').html(rows);

                // 4. Fill Final Balances
                $('#lblTotalPaid').text(res.summary.totalPaid.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                $('#lblBalance').text(res.summary.balance.toLocaleString('en-US', { minimumFractionDigits: 2 }));

                // Show the Ledger Panel
                $('#ledgerPanel').removeClass('is-hidden');
            },
            error: function () {
                $('#loader').addClass('is-hidden');
                $('#uiAlert').text("An error occurred while fetching your ledger.").removeClass('is-hidden');
            }
        });
    }

});