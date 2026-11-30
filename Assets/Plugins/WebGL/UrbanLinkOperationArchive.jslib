mergeInto(LibraryManager.library, {
  UrbanLinkSyncOperationArchive: function () {
    FS.syncfs(false, function (error) {
      if (error) console.warn('UrbanLink: operation archive could not be synchronized.', error);
    });
  }
});
