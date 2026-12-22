(function () {
  // GitHub Pages project sites use https://OWNER.github.io/REPO/.
  // Set this to "OWNER/REPO" to use a custom domain or preview GitHub links locally.
  const configuredRepository = "";
  let repository = configuredRepository;
  const match = location.hostname.match(/^([a-z0-9-]+)\.github\.io$/i);
  if (!repository && match) {
    const owner = match[1];
    const segment = location.pathname.split("/").filter(Boolean)[0];
    const repo = segment && segment !== "index.html" ? segment : owner + ".github.io";
    repository = owner + "/" + repo;
  }
  if (!/^[a-z0-9-]+\/[a-z0-9_.-]+$/i.test(repository)) return;
  const base = "https://github.com/" + repository;
  const download = document.getElementById("download");
  download.href = base + "/releases/latest/download/PocketBuild.exe";
  download.removeAttribute("download");
  const repoLink = document.getElementById("repo");
  repoLink.href = base;
  repoLink.textContent = "GitHub";
})();
