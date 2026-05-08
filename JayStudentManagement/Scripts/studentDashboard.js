$(document).ready(function () {

    loadMyData();

    function loadMyData() {
        $.ajax({
            url: '/Student/GetMyData',
            type: 'GET',
            success: function (res) {
                if (!res.success) {
                    $('#paymentTableBody').html(`<tr><td colspan="4" class="has-text-danger has-text-centered">${res.message}</td></tr>`);
                    return;
                }

                // 1. Fill Profile
                $('#lblStudentId').text(res.profile.studentId);
                $('#lblCourse').text(res.profile.course);
                $('#lblYear').text(res.profile.yearLevel);
                $('#lblSy').text(res.profile.sy);
                $('#lblUnits').text(res.profile.units);

                // 2. Fill Financials
                if (res.financials.isAssessed) {
                    $('#lblNet').text(res.financials.netAssessed.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                    $('#lblPaid').text(res.financials.totalPaid.toLocaleString('en-US', { minimumFractionDigits: 2 }));
                    $('#lblBalance').text(res.financials.balance.toLocaleString('en-US', { minimumFractionDigits: 2 }));

                    $('#unassessedMsg').addClass('is-hidden');
                    $('#financialDetails').removeClass('is-hidden');
                } else {
                    $('#financialDetails').addClass('is-hidden');
                    $('#unassessedMsg').removeClass('is-hidden');
                }

                // 3. Fill Payment History
                var rows = '';
                if (res.payments.length === 0) {
                    rows = '<tr><td colspan="4" class="has-text-centered has-text-grey is-italic">No payments found.</td></tr>';
                } else {
                    $.each(res.payments, function (i, p) {
                        rows += `<tr>
                                    <td class="has-text-grey">${p.Date}</td>
                                    <td><strong>#${p.ReceiptNo}</strong></td>
                                    <td>${p.Term}</td>
                                    <td class="has-text-right has-text-success has-text-weight-bold">
                                        $${p.Amount.toLocaleString('en-US', { minimumFractionDigits: 2 })}
                                    </td>
                                 </tr>`;
                    });
                }
                $('#paymentTableBody').html(rows);
            },
            error: function () {
                console.error("Failed to load student data.");
            }
        });
    }

});