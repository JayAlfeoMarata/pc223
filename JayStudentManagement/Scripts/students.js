$(document).ready(function () {

    loadDropdowns();
    loadData();

    function loadDropdowns() {
        $.ajax({
            url: '/Students/GetFormData',
            type: 'GET',
            success: function (data) {
                if (data) {
                    var courseOpts = '<option value="">-- Select Course --</option>';
                    $.each(data.courses, function (i, c) { courseOpts += `<option value="${c.ID}">${c.Name}</option>`; });
                    $('#ddlCourse').html(courseOpts);

                    var schOpts = '<option value="0">-- None --</option>';
                    $.each(data.scholarships, function (i, s) { schOpts += `<option value="${s.ID}">${s.Name}</option>`; });
                    $('#ddlScholarship').html(schOpts);
                }
            }
        });
    }

    // Load Data - Now includes Edit/Delete Buttons!
    function loadData() {
        $.ajax({
            url: '/Students/ListStudents',
            type: 'GET',
            success: function (data) {
                var rows = '';
                $.each(data, function (i, item) {
                    // Note: We need the raw CourseID and ScholarshipID to populate the edit dropdowns correctly.
                    // Because your original GetList query didn't pull those raw IDs, we will just fetch the whole list 
                    // and use basic DOM matching, or you can pass data-attributes. For simplicity, we just pass the text.
                    rows += `<tr>
                                <td><strong>${item.StudentID}</strong></td>
                                <td>${item.FullName}</td>
                                <td>${item.CourseCode}</td>
                                <td>${item.YearLevel}</td>
                                <td>${item.SchoolYear}</td>
                                <td>${item.EnrolledUnits}</td>
                                <td><span class="tag is-light">${item.ScholarshipName}</span></td>
                                <td class="has-text-right">
                                    <button class="button is-small is-info is-light btn-edit" 
                                            data-id="${item.StudentID}"
                                            data-name="${item.FullName}"
                                            data-course="${item.CourseCode}"
                                            data-year="${item.YearLevel}"
                                            data-sy="${item.SchoolYear}"
                                            data-units="${item.EnrolledUnits}"
                                            data-sch="${item.ScholarshipName}">Edit</button>
                                    <button class="button is-small is-danger is-light btn-delete" 
                                            data-id="${item.StudentID}">Delete</button>
                                </td>
                             </tr>`;
                });
                $('#dataTableBody').html(rows);
            }
        });
    }

    function openModal() { $('#dataModal').addClass('is-active'); $('#modalAlert').addClass('is-hidden'); }
    function closeModal() { $('#dataModal').removeClass('is-active'); }

    // ADD NEW BTN
    $('#btnAddNew').click(function () {
        $('#hdnIsEdit').val('0');
        $('#txtStudentId').prop('disabled', false); // Can type ID on new
        $('#txtStudentId').val('');
        $('#txtFullName').val('');
        $('#ddlCourse').val('');
        $('#txtYearLevel').val('');
        $('#txtSchoolYear').val('');
        $('#txtUnits').val('');
        $('#ddlScholarship').val('0');
        openModal();
    });

    $('#btnCloseModal, #btnCloseModalX').click(function () { closeModal(); });

    // SAVE OR UPDATE
    $('#btnSave').click(function () {
        var isEdit = $('#hdnIsEdit').val() === "1";
        var stuId = $('#txtStudentId').val().trim();
        var name = $('#txtFullName').val().trim();
        var courseId = $('#ddlCourse').val();
        var year = $('#txtYearLevel').val();
        var sy = $('#txtSchoolYear').val().trim();
        var units = $('#txtUnits').val();
        var schId = $('#ddlScholarship').val();

        var $btn = $(this);

        if (stuId === "" || name === "" || courseId === "" || year === "" || sy === "" || units === "") {
            $('#modalAlert').text("All fields except Scholarship are required.").removeClass('is-hidden');
            return;
        }

        if (parseInt(year) < 1 || parseInt(units) < 1) {
            $('#modalAlert').text("Year level and Units must be greater than 0.").removeClass('is-hidden');
            return;
        }

        $btn.addClass('is-loading');

        // Determine URL based on Insert vs Update
        var postUrl = isEdit ? '/Students/Update' : '/Students/Register';

        $.ajax({
            url: postUrl,
            type: 'POST',
            data: {
                studentId: stuId, fullName: name, courseId: courseId,
                yearLevel: year, schoolYear: sy, units: units, scholarshipId: schId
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

    // OPEN EDIT MODAL
    $(document).on('click', '.btn-edit', function () {
        $('#hdnIsEdit').val('1'); // Flag as edit mode
        $('#txtStudentId').prop('disabled', true); // Lock ID so they can't change primary key

        $('#txtStudentId').val($(this).data('id'));
        $('#txtFullName').val($(this).data('name'));
        $('#txtYearLevel').val($(this).data('year'));
        $('#txtSchoolYear').val($(this).data('sy'));
        $('#txtUnits').val($(this).data('units'));

        // To set dropdowns by text instead of ID (since we didn't fetch raw IDs in the table)
        var courseText = $(this).data('course');
        $("#ddlCourse option").filter(function () { return $(this).text() == courseText; }).prop('selected', true);

        var schText = $(this).data('sch');
        if (schText !== "None") {
            $("#ddlScholarship option").filter(function () { return $(this).text() == schText; }).prop('selected', true);
        } else {
            $('#ddlScholarship').val('0');
        }

        openModal();
    });

    // DELETE ACTION
    $(document).on('click', '.btn-delete', function () {
        var id = $(this).data('id');
        var $btn = $(this);
        $btn.addClass('is-loading');

        $.ajax({
            url: '/Students/Delete',
            type: 'POST',
            data: { studentId: id },
            success: function (response) {
                if (response.success) {
                    loadData();
                } else {
                    $btn.removeClass('is-loading');
                    $btn.closest('td').append(`<span class="has-text-danger is-size-7 is-block mt-1">${response.message}</span>`);
                }
            }
        });
    });

});