POCKETBUILD WEBSITE

This is a static website. Open index.html to preview it locally.
The local download uses the included PocketBuild.exe.

Publish with GitHub Pages
1. Create a GitHub repository and upload index.html, style.css and site.js
   to the repository root. You may also include this README.
2. Create a GitHub Release and attach PocketBuild.exe as a release asset.
   Keep the asset filename exactly PocketBuild.exe.
3. In repository Settings > Pages, select Deploy from a branch, then
   select your branch and / (root). Save.
4. Open the Pages URL shown by GitHub. The site detects the repository
   from OWNER.github.io/REPO and links to the latest release asset.

For a custom domain, edit configuredRepository in site.js to "OWNER/REPO".
The download uses the latest published release. Publish a release before
sharing the website. GitHub Pages does not build or publish the EXE itself.

PocketBuild is a portable Windows organizer. It does not install IPAs.
