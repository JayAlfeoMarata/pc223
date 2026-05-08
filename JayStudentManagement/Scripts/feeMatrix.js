$(document).ready(function () {

    // Load courses into dropdown AND load table data on startup
    loadCoursesDropdown();
    loadData();

    function loadCoursesDropdown() {
        $.ajax({
            url: '/Admin/ListCourses',
            type: 'GET',
            success: function (data) {
                var options = '<option value="">-- Select Course --</option>';
                $.each(data, function (i, course) {
                    options += `<option value="${course.CourseID}">${course.CourseCode}</option>`;
                });
                $('#ddlCourse').html(options);
            }
        });
    }

    function loadData() {
        $.ajax({
            url: '/Admin/ListFeeMatrix',
            type: 'GET',
            success: function (data) {
                var rows = '';
                $.each(data, function (i, item) {
                    rows += `<tr>
                                <td><strong>${item.SchoolYear}</strong></td>
                                <td>${item.CourseCode}</td>
                                <td class="has-text-right">${item.TuitionPerUnit.toFixed(2)}</td>
                                <td class="has-text-right">${item.RegFee.toFixed(2)}</td>
                                <td class="has-text-right">${item.MiscFee.toFixed(2)}</td>
                                <td class="has-text-right">${item.LabFee.toFixed(2)}</td>
                                <td class="has-text-right">
                                    <button class="button is-small is-info is-light btn-edit" 
                                            data-id="${item.MatrixID}" 
                                            data-course="${item.CourseID}" 
                                            data-sy="${item.SchoolYear}"
                                            data-tuit="${item.TuitionPerUnit}"
                                            data-reg="${item.RegFee}"
                                            data-misc="${item.MiscFee}"
                                            data-lab="${item.LabFee}">Edit</button>
                                    <button class="button is-small is-danger is-light btn-delete" 
                                            data-id="${item.MatrixID}">Delete</button>
                                </td>
                             </tr>`;
                });
                $('#dataTableBody').html(rows);
            }
        });
    }

    // Modal controls
    function openModal() { $('#dataModal').addClass('is-active'); $('#modalAlert').addClass('is-hidden'); }
    function closeModal() { $('#dataModal').removeClass('is-active'); }

    $('#btnAddNew').click(function () {
        $('#modalTitle').text('Add Fee Matrix');
        $('#hdnId').val('0');
        $('#txtSchoolYear').val('');
        $('#ddlCourse').val('');
        $('#txtTuition').val('');
        $('#txtReg').val('');
        $('#txtMisc').val('');
        $('#txtLab').val('');
        openModal();
    });

    $('#btnCloseModal, #btnCloseModalX').click(function () { closeModal(); });

    // Save
    $('#btnSave').click(function () {
        var id = $('#hdnId').val();
        var sy = $('#txtSchoolYear').val().trim();
        var courseId = $('#ddlCourse').val();
        var tuit = $('#txtTuition').val();
        var reg = $('#txtReg').val();
        var misc = $('#txtMisc').val();
        var lab = $('#txtLab').val();

        var $btn = $(this);

        // Validation for empty fields
        if (sy === "" || courseId === "" || tuit === "" || reg === "" || misc === "" || lab === "") {
            $('#modalAlert').text("All fields are required.").removeClass('is-hidden');
            return;
        }

        // STRICT VALIDATION: Prevent negative values
        if (parseFloat(tuit) < 0 || parseFloat(reg) < 0 || parseFloat(misc) < 0 || parseFloat(lab) < 0) {
            $('#modalAlert').text("Fee amounts cannot be negative.").removeClass('is-hidden');
            return;
        }

        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/SaveFeeMatrix',
            type: 'POST',
            data: {
                id: id, courseId: courseId, schoolYear: sy,
                tuition: tuit, reg: reg, misc: misc, lab: lab
            },
            success: function (response) {
                $btn.removeClass('is-loading');
                if (response.success) {
                    closeModal();
                    loadData();
                } else {
                    $('#modalAlert').text(response.message).removeClass('is-hidden');
                }
            }
        });
    });

    // Populate Edit Modal
    $(document).on('click', '.btn-edit', function () {
        $('#modalTitle').text('Edit Fee Matrix');
        $('#hdnId').val($(this).data('id'));
        $('#txtSchoolYear').val($(this).data('sy'));
        $('#ddlCourse').val($(this).data('course'));
        $('#txtTuition').val($(this).data('tuit'));
        $('#txtReg').val($(this).data('reg'));
        $('#txtMisc').val($(this).data('misc'));
        $('#txtLab').val($(this).data('lab'));
        openModal();
    });

    // Delete
    $(document).on('click', '.btn-delete', function () {
        var id = $(this).data('id');
        var $btn = $(this);
        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/DeleteFeeMatrix',
            type: 'POST',
            data: { id: id },
            success: function (response) {
                if (response.success) loadData();
                else {
                    $btn.removeClass('is-loading');
                    $btn.closest('td').append(`<span class="has-text-danger is-size-7 is-block mt-1">${response.message}</span>`);
                }
            }
        });
    });

});