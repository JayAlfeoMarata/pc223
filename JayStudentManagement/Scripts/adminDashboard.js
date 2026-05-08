$(document).ready(function () {

    // Automatically fetch dashboard data on load
    loadDashboard();

    function loadDashboard() {
        $.ajax({
            url: '/Admin/GetDashboardMetrics',
            type: 'GET',
            success: function (res) {
                if (!res.success) {
                    console.error("Failed to load dashboard:", res.message);
                    return;
                }

                // 1. Populate Top Cards
                $('#lblTotalStudents').text(res.metrics.totalStudents);

                // .toLocaleString() adds commas for thousands (e.g. 1,000.00)
                $('#lblAssessed').text(res.metrics.totalAssessed.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                $('#lblPaid').text(res.metrics.totalPaid.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                $('#lblOutstanding').text(res.metrics.totalOutstanding.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
                $('#lblRate').text(res.metrics.collectionRate);

                // 2. Populate Recent Payments Widget
                var payRows = '';
                if (res.recentPayments.length === 0) {
                    payRows = '<tr><td colspan="3" class="has-text-centered has-text-grey">No payments recorded yet.</td></tr>';
                } else {
                    $.each(res.recentPayments, function (i, p) {
                        payRows += `<tr>
                                        <td class="has-text-grey">${p.Date}</td>
                                        <td><strong>${p.Name}</strong></td>
                                        <td class="has-text-right has-text-success has-text-weight-bold">
                                            $${p.Amount.toLocaleString('en-US', { minimumFractionDigits: 2 })}
                                        </td>
                                    </tr>`;
                    });
                }
                $('#tblRecentPayments').html(payRows);

                // 3. Populate Population Widget
                var popRows = '';
                if (res.popByCourse.length === 0) {
                    popRows = '<tr><td colspan="2" class="has-text-centered has-text-grey">No students registered.</td></tr>';
                } else {
                    $.each(res.popByCourse, function (i, c) {
                        popRows += `<tr>
                                        <td><span class="tag is-info is-light">${c.CourseCode}</span></td>
                                        <td class="has-text-right"><strong>${c.Count}</strong></td>
                                    </tr>`;
                    });
                }
                $('#tblPopulation').html(popRows);
            },
            error: function () {
                console.error("AJAX Error fetching dashboard metrics.");
            }
        });
    }

});