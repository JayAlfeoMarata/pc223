$(document).ready(function () {
    loadData();

    function loadData() {
        $.ajax({
            url: '/Admin/ListScholarships',
            type: 'GET',
            success: function (data) {
                var rows = '';
                $.each(data, function (i, item) {
                    rows += `<tr>
                                <td><strong>${item.ScholarshipName}</strong></td>
                                <td><span class="tag is-success is-light">${item.DiscountPercent}%</span></td>
                                <td class="has-text-right">
                                    <button class="button is-small is-info is-light btn-edit" 
                                            data-id="${item.ScholarshipID}" 
                                            data-name="${item.ScholarshipName}" 
                                            data-percent="${item.DiscountPercent}">Edit</button>
                                    <button class="button is-small is-danger is-light btn-delete" 
                                            data-id="${item.ScholarshipID}">Delete</button>
                                </td>
                             </tr>`;
                });
                $('#dataTableBody').html(rows);
            }
        });
    }

    function openModal() { $('#dataModal').addClass('is-active'); $('#modalAlert').addClass('is-hidden'); }
    function closeModal() { $('#dataModal').removeClass('is-active'); }

    $('#btnAddNew').click(function () {
        $('#modalTitle').text('Add Scholarship');
        $('#hdnId').val('0');
        $('#txtName').val('');
        $('#txtPercent').val('');
        openModal();
    });

    $('#btnCloseModal, #btnCloseModalX').click(function () { closeModal(); });

    $('#btnSave').click(function () {
        var id = $('#hdnId').val();
        var name = $('#txtName').val().trim();
        var percent = $('#txtPercent').val().trim();
        var $btn = $(this);

        if (name === "" || percent === "") {
            $('#modalAlert').text("All fields are required.").removeClass('is-hidden');
            return;
        }

        if (parseFloat(percent) < 0 || parseFloat(percent) > 100) {
            $('#modalAlert').text("Percentage must be between 0 and 100.").removeClass('is-hidden');
            return;
        }

        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/SaveScholarship',
            type: 'POST',
            data: { id: id, name: name, percent: percent },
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

    $(document).on('click', '.btn-edit', function () {
        $('#modalTitle').text('Edit Scholarship');
        $('#hdnId').val($(this).data('id'));
        $('#txtName').val($(this).data('name'));
        $('#txtPercent').val($(this).data('percent'));
        openModal();
    });

    $(document).on('click', '.btn-delete', function () {
        var id = $(this).data('id');
        var $btn = $(this);
        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/DeleteScholarship',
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