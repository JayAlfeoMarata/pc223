$(document).ready(function () {

    // Load data on page load
    loadData();

    // 1. READ: Load Table via AJAX
    function loadData() {
        $.ajax({
            url: '/Admin/ListDiscounts',
            type: 'GET',
            success: function (data) {
                var rows = '';
                $.each(data, function (i, item) {
                    rows += `<tr>
                                <td><strong>${item.DiscountName}</strong></td>
                                <td><span class="tag is-success is-light">${item.DiscountPercent}%</span></td>
                                <td class="has-text-right">
                                    <button class="button is-small is-info is-light btn-edit" 
                                            data-id="${item.DiscountID}" 
                                            data-name="${item.DiscountName}" 
                                            data-percent="${item.DiscountPercent}">Edit</button>
                                    <button class="button is-small is-danger is-light btn-delete" 
                                            data-id="${item.DiscountID}">Delete</button>
                                </td>
                             </tr>`;
                });
                $('#dataTableBody').html(rows);
            }
        });
    }

    // Modal Controls
    function openModal() {
        $('#dataModal').addClass('is-active');
        $('#modalAlert').addClass('is-hidden');
    }

    function closeModal() {
        $('#dataModal').removeClass('is-active');
    }

    $('#btnAddNew').click(function () {
        $('#modalTitle').text('Add Discount');
        $('#hdnId').val('0'); // 0 means insert
        $('#txtName').val('');
        $('#txtPercent').val('');
        openModal();
    });

    $('#btnCloseModal, #btnCloseModalX').click(function () {
        closeModal();
    });

    // 2. CREATE / UPDATE via AJAX
    $('#btnSave').click(function () {
        var id = $('#hdnId').val();
        var name = $('#txtName').val().trim();
        var percent = $('#txtPercent').val().trim();
        var $btn = $(this);

        // Validation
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
            url: '/Admin/SaveDiscount',
            type: 'POST',
            data: { id: id, name: name, percent: percent },
            success: function (response) {
                $btn.removeClass('is-loading');
                if (response.success) {
                    closeModal();
                    loadData(); // Refresh table seamlessly
                } else {
                    $('#modalAlert').text(response.message).removeClass('is-hidden');
                }
            }
        });
    });

    // 3. Populate Edit Modal
    $(document).on('click', '.btn-edit', function () {
        $('#modalTitle').text('Edit Discount');
        $('#hdnId').val($(this).data('id'));
        $('#txtName').val($(this).data('name'));
        $('#txtPercent').val($(this).data('percent'));
        openModal();
    });

    // 4. DELETE via AJAX
    $(document).on('click', '.btn-delete', function () {
        var id = $(this).data('id');
        var $btn = $(this);

        $btn.addClass('is-loading');

        $.ajax({
            url: '/Admin/DeleteDiscount',
            type: 'POST',
            data: { id: id },
            success: function (response) {
                if (response.success) {
                    loadData(); // Refresh table
                } else {
                    $btn.removeClass('is-loading');
                    // Append an error message directly to the UI
                    $btn.closest('td').append(`<span class="has-text-danger is-size-7 is-block mt-1">${response.message}</span>`);
                }
            }
        });
    });

});