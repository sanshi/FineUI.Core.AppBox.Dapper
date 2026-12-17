

using Dapper;
using FineUI.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Crypto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FineUI.Core.AppBox.Dapper.Pages.Admin
{
    [CheckPower("CoreUserView")]
    public partial class UserListModel : AdminPageBase
    {
        #region Fields

        public List<User> Users { get; set; }

        #endregion

        #region Page_Load
        protected async Task Page_LoadAsync(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                var powerCoreUserNew = CheckPower("CoreUserNew");
                var powerCoreUserEdit = CheckPower("CoreUserEdit");
                var powerCoreUserDelete = CheckPower("CoreUserDelete");
                var powerCoreUserChangePassword = CheckPower("CoreUserChangePassword");

                // 根据用户权限控制页面控件的可用状态
                btnNew.Enabled = powerCoreUserNew;
                btnChangeEnableUsers.Enabled = powerCoreUserEdit;
                btnDeletedSelected.Enabled = powerCoreUserDelete;

                // 行内编辑按钮的权限
                Grid1.FindCommand("Edit").Enabled = powerCoreUserEdit;
                // 行内删除按钮的权限
                Grid1.FindCommand("Delete").Enabled = powerCoreUserDelete;
                // 行内删除按钮的权限
                Grid1.FindCommand("ChangePassword").Enabled = powerCoreUserChangePassword;



                // 初始化页面控件属性
                ddlGridPageSize.SelectedValue = ConfigHelper.PageSize.ToString();
                Grid1.PageSize = ConfigHelper.PageSize;

                await LoadDataAsync();
            }
        }

        private async Task LoadDataAsync()
        {
            var q = new QueryableBuilder<User>();

            string searchText = tbxSearchMessage.Text?.Trim();
            if (!String.IsNullOrEmpty(searchText))
            {
                q.AddWhere("(Users.Name LIKE @SearchText OR Users.ChineseName LIKE @SearchText OR Users.EnglishName LIKE @SearchText)");
                q.AddParameter("SearchText", "%" + searchText + "%");
            }

            if (GetIdentityName() != "admin")
            {
                q.AddWhere("Users.Name != 'admin'");
            }

            // 过滤启用状态
            string enableStatus = rblEnableStatus.SelectedValue;
            if (enableStatus != "all")
            {
                q.AddWhere("Users.Enabled = " + (enableStatus == "enabled" ? 1 : 0));
            }


            // 获取总记录数（在添加条件之后，排序和分页之前）
            Grid1.RecordCount = await q.CountAsync();

            // 排列和数据库分页
            var users = await q.SortAndPageAsync(Grid1);

            // 绑定表格数据
            Grid1.DataSource = users;
            Grid1.DataBind();
        } 

        #endregion

        #region Events

        protected async Task Window1_CloseAsync(object sender, WindowCloseEventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task Grid1_SortAsync(object sender, GridSortEventArgs e)
        {
            await LoadDataAsync();
        }

        protected async Task Grid1_PageIndexChangedAsync(object sender, GridPageEventArgs e)
        {
            await LoadDataAsync();
        }


        protected async Task ddlGridPageSize_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            // 设置每页显示的项数
            Grid1.PageSize = Convert.ToInt32(ddlGridPageSize.SelectedValue);

            await LoadDataAsync();
        }

        protected async Task tbxSearchMessage_SearchAsync(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }


        protected async Task rblEnableStatus_SelectedIndexChangedAsync(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        #endregion

        #region 自定义回发

        [CheckPower("CoreUserDelete")]
        protected async Task Grid1_DeleteRowsAsync(object sender, CustomEventArgs e)
        {
            var eventArguments = e.EventArgumentsAsJObject;
            // 删除某些行
            var rowIDs = eventArguments.Value<JArray>("rowIDs").ToObject<int[]>();

            await DeleteRowsAsync(rowIDs);
        }

        [CheckPower("CoreUserEdit")]
        protected async Task Grid1_EnableRowsAsync(object sender, CustomEventArgs e)
        {
            var eventArguments = e.EventArgumentsAsJObject;
            // 禁用启用某些行
            var rowIDs = eventArguments.Value<JArray>("rowIDs").ToObject<int[]>();
            int enabled = eventArguments.Value<string>("action") == "enable" ? 1 : 0;

            // 列表里看不到 admin，但回传的主键不可信：超级管理员不能被禁用
            var adminCount = await DB.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE ID IN @IDs AND Name = 'admin'", new { IDs = rowIDs });
            if (adminCount > 0)
            {
                Alert.ShowInTop("不能修改超级管理员（admin）的启用状态！", MessageBoxKind.Warning);
                return;
            }

            await DB.ExecuteAsync("UPDATE Users SET Enabled = @Enabled WHERE ID IN @IDs", new { IDs = rowIDs, Enabled = enabled });

            await LoadDataAsync();
        }

        private async Task DeleteRowsAsync(int[] rowIDs)
        {
            var usersToDelete = (await DB.QueryAsync<User>("SELECT * FROM Users WHERE ID IN @IDs", new { IDs = rowIDs })).ToList();
            
            if (usersToDelete.Any(u => u.Name == "admin"))
            {
                Alert.ShowInTop("不能删除超级管理员（admin）！", MessageBoxKind.Warning);
                return;
            }


            await DB.ExecuteAsync("DELETE FROM Users WHERE ID IN @IDs", new { IDs = rowIDs });

            await LoadDataAsync();
        }

        #endregion


        #region Grid1_Delete

        [CheckPower("CoreUserDelete")]
        protected async Task Grid1_DeleteAsync(object sender, GridRowCommandEventArgs e)
        {
            // 删除行
            var rowID = Convert.ToInt32(e.RowID);

            await DeleteRowsAsync(new int[] { rowID });
        }

        #endregion


    }
}
