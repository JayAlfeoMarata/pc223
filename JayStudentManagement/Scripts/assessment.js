$(document).ready(function () {

    loadStudents();

    // Global variables to hold active data for math
    var g_units = 0;
    var g_schPercent = 0;
    var g_tuitionUnit = 0;
    var g_reg = 0, g_misc = 0, g_lab = 0;
    var g_schoolYear = "";

    function loadStudents() {
        $.ajax({
            url: '/Assessment/GetStudents',
            type: 'GET',
            success: function (data) {
                var opts = '<option value="">-- Select Student to Assess --</option>';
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

    // Trigger calculation when a student is selected
    $('#ddlStudent').change(function () {
        var studentId = $(this).val();
        $('#assessmentPanel').addClass('is-hidden');
        $('#uiAlert, #uiSuccess').addClass('is-hidden');

        if (!studentId) return;

        $.ajax({
            url: '/Assessment/GetAssessmentData',
            type: 'GET',
            data: { studentId: studentId },
            success: function (res) {
                if (!res.success) {
                    showAlert(res.message);
                    return;
                }

                // Load active data
                g_schoolYear = res.schoolYear;
                g_units = res.units;
                g_schPercent = res.scholarshipPercent;
                g_tuitionUnit = res.matrix.tuition;
                g_reg = res.matrix.reg;
                g_misc = res.matrix.misc;
                g_lab = res.matrix.lab;

                // Load discounts dropdown
                var discOpts = '<option value="0" data-pct="0">-- No Additional Discount --</option>';
                $.each(res.discounts, function (i, d) {
                    discOpts += `<option value="${d.ID}" data-pct="${d.Percent}">${d.Name} (${d.Percent}%)</option>`;
                });
                $('#ddlDiscount').html(discOpts);

                // Populate UI Labels
                $('#lblSchoolYear').text('SY: ' + g_schoolYear);
                $('#lblUnits').text(g_units);
                $('#lblTuitUnit').text(g_tuitionUnit.toFixed(2));
                $('#lblReg').text(g_reg.toFixed(2));
                $('#lblMisc').text(g_misc.toFixed(2));
                $('#lblLab').text(g_lab.toFixed(2));
                $('#lblSchPct').text(g_schPercent);

                calculateTotals();
                $('#assessmentPanel').removeClass('is-hidden');
            }
        });
    });

    // Re-calculate if extra discount changes
    $('#ddlDiscount').change(function () {
        calculateTotals();
    });

    // Core Math Engine
    function calculateTotals() {
        var totalTuition = g_units * g_tuitionUnit;
        var grossTotal = totalTuition + g_reg + g_misc + g_lab;

        var schDeduction = grossTotal * (g_schPercent / 100);

        // Get selected discount percent
        var discPercent = parseFloat($('#ddlDiscount').find(':selected').data('pct')) || 0;
        var discDeduction = grossTotal * (discPercent / 100);

        var netTotal = grossTotal - schDeduction - discDeduction;
        if (netTotal < 0) netTotal = 0; // Prevent negative bill

        // Update UI Summary
        $('#lblTotalTuit').text(totalTuition.toFixed(2));
        $('#lblGross').text(grossTotal.toFixed(2));
        $('#lblSchDed').text(schDeduction.toFixed(2));
        $('#lblDiscDed').text(discDeduction.toFixed(2));
        $('#lblNet').text(netTotal.toFixed(2));

        // Update Term Targets
        $('#termP').text((netTotal * 0.53).toFixed(2));
        $('#termM').text((netTotal * 0.64).toFixed(2));
        $('#termS').text((netTotal * 0.75).toFixed(2));
        $('#termF').text((netTotal * 1.00).toFixed(2));
    }

    // Save Assessment
    $('#btnSave').click(function () {
        var studentId = $('#ddlStudent').val();
        var $btn = $(this);

        // Scrape values directly from the DOM labels we computed
        var gross = parseFloat($('#lblGross').text());
        var schDed = parseFloat($('#lblSchDed').text());
        var discDed = parseFloat($('#lblDiscDed').text());
        var net = parseFloat($('#lblNet').text());

        $btn.addClass('is-loading').prop('disabled', true);

        $.ajax({
            url: '/Assessment/SaveAssessment',
            type: 'POST',
            data: {
                studentId: studentId,
                schoolYear: g_schoolYear,
                gross: gross,
                schDed: schDed,
                discDed: discDed,
                net: net
            },
            success: function (res) {
                $btn.removeClass('is-loading').prop('disabled', false);
                if (res.success) {
                    $('#assessmentPanel').addClass('is-hidden');
                    $('#ddlStudent').val(''); // reset dropdown
                    showAlert(res.message, true); // show green success
                } else {
                    showAlert(res.message);
                }
            }
        });
    });

});