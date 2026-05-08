$(document).ready(function () {

    // Load courses on page load
    loadCourses();

    // 1. READ: Load Table via AJAX
    function loadCourses() {
        $.ajax({
            url: '/Admin/ListCourses',
            type: 'GET',
            success: function (data) {
                var rows = '';
                $.each(data, function (i, course) {
                    rows += `<tr>
                                <td><strong>${course.CourseCode}</strong></td>
                                <td>${course.CourseName}</td>
                                <td class="has-text-right">
                                    <button class="button is-small is-info is-light btn-edit" 
                                            data-id="${course.CourseID}" 
                                            data-code="${course.CourseCode}" 
                                            data-name="${course.CourseName}">Edit</button>
                                    <button class="button is-small is-danger is-light btn-delete" 
                                            data-id="${course.CourseID}">Delete</button>
                                </td>
                             </tr>`;
                });
                $('#courseTableBody').html(rows);
            }
        });
    }

    // Modal Controls
    function openModal() {
        $('#courseModal').addClass('is-active');
        $('#modalAlert').addClass('is-hidden');
    }
    function closeModal() {
        $('#courseModal').removeClass('is-active');
    }

    $('#btnAddNew').click(function () {
        $('#modalTitle').text('Add Course');
        $('#hdnCourseId').val('0'); // 0 means insert
        $('#txtCourseCode').val('');
        $('#txtCourseName').val('');
        openModal();
    });

    $('#btnCloseModal, #btnCloseModalX').click(function () {
        closeModal();
    });

    // 2. CREATE / UPDATE via AJAX
    $('#btnSaveCourse').click(function () {
        var id = $('#hdnCourseId').val();
        var code = $('#txtCourseCode').val().trim();
        var name = $('#txtCourseName').val().trim();
        var $btn = $(this);

        if (code === "" || name === "") {
            $('#modalAlert').text("All fields are required.").removeClass('is-hidden');
            return;
        }

        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/SaveCourse',
            type: 'POST',
            data: { courseId: id, courseCode: code, courseName: name },
            success: function (response) {
                $btn.removeClass('is-loading');
                if (response.success) {
                    closeModal();
                    loadCourses(); // Refresh table seamlessly
                } else {
                    $('#modalAlert').text(response.message).removeClass('is-hidden');
                }
            }
        });
    });

    // 3. Populate Edit Modal
    // We use document.on('click') because the buttons are dynamically added via AJAX
    $(document).on('click', '.btn-edit', function () {
        $('#modalTitle').text('Edit Course');
        $('#hdnCourseId').val($(this).data('id'));
        $('#txtCourseCode').val($(this).data('code'));
        $('#txtCourseName').val($(this).data('name'));
        openModal();
    });

    // 4. DELETE via AJAX
    $(document).on('click', '.btn-delete', function () {
        var id = $(this).data('id');

        // Custom simple confirmation UI (since window.confirm/alert is banned)
        // We will just do a direct delete here, but standard best practice 
        // without alert() would be a delete confirmation modal.
        var $btn = $(this);
        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/DeleteCourse',
            type: 'POST',
            data: { courseId: id },
            success: function (response) {
                if (response.success) {
                    loadCourses(); // Refresh table
                } else {
                    $btn.removeClass('is-loading');
                    // We append an error row directly below the button if delete fails
                    $btn.closest('td').append(`<span class="has-text-danger is-size-7 is-block mt-1">${response.message}</span>`);
                }
            }
        });
    });

});